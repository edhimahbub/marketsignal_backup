using System.Net;
using System.Text;
using System.Text.Json;
using MarketSignal.Api.Options;
using MarketSignal.Domain.Entities;
using MarketSignal.Infrastructure.Persistence;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace MarketSignal.Api.Services;

public class SignalEmailHostedService(
    MongoDbContext dbContext,
    IHttpClientFactory httpClientFactory,
    IOptions<SignalAlertOptions> options,
    ILogger<SignalEmailHostedService> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await ProcessSignalsAsync(stoppingToken);

            var interval = TimeSpan.FromSeconds(Math.Max(10, options.Value.PollIntervalSeconds));
            await Task.Delay(interval, stoppingToken);
        }
    }

    private async Task ProcessSignalsAsync(CancellationToken cancellationToken)
    {
        var currentOptions = options.Value;
        var recipients = currentOptions.GetRecipients();

        if (!currentOptions.Enabled || recipients.Count == 0)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(currentOptions.EmailEndpoint) || string.IsNullOrWhiteSpace(currentOptions.EmailApiKey))
        {
            logger.LogWarning("Signal email is enabled, but EmailEndpoint or EmailApiKey is missing.");
            return;
        }

        try
        {
            var cutoff = DateTime.UtcNow.AddMinutes(-Math.Max(1, currentOptions.MaxSignalAgeMinutes));
            var filter = Builders<NewsItem>.Filter.And(
                Builders<NewsItem>.Filter.Or(
                    Builders<NewsItem>.Filter.Gte(x => x.PublishedAt, cutoff),
                    Builders<NewsItem>.Filter.Gte(x => x.CreatedAt, cutoff)),
                Builders<NewsItem>.Filter.Gte(x => x.RankingScore, currentOptions.MinRankingScore),
                Builders<NewsItem>.Filter.Gte(x => x.ImpactScore, currentOptions.MinImpactScore),
                Builders<NewsItem>.Filter.In(x => x.Sentiment, new[] { "Positive", "Negative" }));

            var candidates = await dbContext.NewsItems
                .Find(filter)
                .SortByDescending(x => x.RankingScore)
                .ThenByDescending(x => x.PublishedAt)
                .Limit(20)
                .ToListAsync(cancellationToken);

            foreach (var newsItem in candidates)
            {
                await SendSignalEmailAsync(newsItem, recipients, currentOptions, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Signal email job failed.");
        }
    }

    private async Task SendSignalEmailAsync(
        NewsItem newsItem,
        IReadOnlyList<string> configuredRecipients,
        SignalAlertOptions currentOptions,
        CancellationToken cancellationToken)
    {
        var existingFilter = Builders<SignalAlert>.Filter.And(
            Builders<SignalAlert>.Filter.Eq(x => x.NewsItemId, newsItem.Id),
            Builders<SignalAlert>.Filter.Eq(x => x.Channel, "Email"));

        var alreadyRecordedRecipients = await dbContext.SignalAlerts
            .Find(existingFilter)
            .Project(x => x.Recipient)
            .ToListAsync(cancellationToken);

        var newRecipients = configuredRecipients
            .Except(alreadyRecordedRecipients, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (newRecipients.Count == 0)
        {
            return;
        }

        var direction = newsItem.Sentiment.Equals("Positive", StringComparison.OrdinalIgnoreCase)
            ? "LONG"
            : "SHORT";

        var payload = BuildPayload(newsItem, direction);
        var signalAlerts = newRecipients.Select(recipient => new SignalAlert
        {
            NewsItemId = newsItem.Id,
            Channel = "Email",
            Recipient = recipient,
            Direction = direction,
            Score = newsItem.RankingScore,
            Status = "Pending",
            Payload = payload,
            CreatedAt = DateTime.UtcNow
        }).ToList();

        await dbContext.SignalAlerts.InsertManyAsync(signalAlerts, cancellationToken: cancellationToken);

        try
        {
            var response = await httpClientFactory.CreateClient().SendAsync(
                BuildEmailRequest(newsItem, direction, newRecipients, currentOptions.EmailEndpoint, currentOptions.EmailApiKey),
                cancellationToken);

            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
            var emailAccepted = response.IsSuccessStatusCode && IsSuccessfulEmailResponse(responseText);
            var status = emailAccepted ? "Sent" : "Failed";
            var now = DateTime.UtcNow;
            var update = Builders<SignalAlert>.Update
                .Set(x => x.Status, status)
                .Set(x => x.UpdatedAt, now)
                .Set(x => x.SentAt, emailAccepted ? now : null)
                .Set(x => x.ErrorMessage, emailAccepted ? null : Truncate(responseText));

            await dbContext.SignalAlerts.UpdateManyAsync(
                Builders<SignalAlert>.Filter.In(x => x.Id, signalAlerts.Select(x => x.Id)),
                update,
                cancellationToken: cancellationToken);

            if (!emailAccepted)
            {
                logger.LogWarning(
                    "Signal email failed for news item {NewsItemId}. Status: {StatusCode}. Response: {Response}",
                    newsItem.Id,
                    response.StatusCode,
                    responseText);
            }
        }
        catch (Exception ex)
        {
            var now = DateTime.UtcNow;
            var update = Builders<SignalAlert>.Update
                .Set(x => x.Status, "Failed")
                .Set(x => x.UpdatedAt, now)
                .Set(x => x.ErrorMessage, Truncate(ex.Message));

            await dbContext.SignalAlerts.UpdateManyAsync(
                Builders<SignalAlert>.Filter.In(x => x.Id, signalAlerts.Select(x => x.Id)),
                update,
                cancellationToken: cancellationToken);

            logger.LogError(ex, "Signal email delivery failed for news item {NewsItemId}.", newsItem.Id);
        }
    }

    private static HttpRequestMessage BuildEmailRequest(
        NewsItem newsItem,
        string direction,
        IReadOnlyList<string> recipients,
        string endpoint,
        string apiKey)
    {
        var body = new
        {
            to = recipients,
            subject = BuildEmailSubject(newsItem, direction),
            message = BuildEmailMessage(newsItem, direction),
            is_html = true,
            softfire_api_key = apiKey
        };

        var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Softfire-Api-Key", apiKey);

        return request;
    }

    private static bool IsSuccessfulEmailResponse(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
        {
            return true;
        }

        try
        {
            using var document = JsonDocument.Parse(responseText);
            var root = document.RootElement;

            if (root.TryGetProperty("success", out var success) && success.ValueKind == JsonValueKind.False)
            {
                return false;
            }

            if (root.TryGetProperty("status", out var status)
                && status.ValueKind == JsonValueKind.String
                && status.GetString()?.Equals("error", StringComparison.OrdinalIgnoreCase) == true)
            {
                return false;
            }

            if (root.TryGetProperty("error", out var error) && error.ValueKind != JsonValueKind.Null)
            {
                return false;
            }
        }
        catch (JsonException)
        {
            return true;
        }

        return true;
    }

    private static string Truncate(string value)
    {
        return value[..Math.Min(value.Length, 1000)];
    }

    private static string BuildEmailSubject(NewsItem newsItem, string direction)
    {
        var asset = GetAssetName(newsItem);
        return $"MarketSignal Alert: {direction} {asset} | Score {newsItem.RankingScore:0}%";
    }

    private static string BuildEmailMessage(NewsItem newsItem, string direction)
    {
        var asset = GetAssetName(newsItem);
        var category = string.IsNullOrWhiteSpace(newsItem.Category) ? "News Feed" : newsItem.Category;
        var summary = string.IsNullOrWhiteSpace(newsItem.Summary) ? "No summary available." : newsItem.Summary;
        var headline = string.IsNullOrWhiteSpace(newsItem.Title) ? "Market signal detected" : newsItem.Title;
        var source = string.IsNullOrWhiteSpace(newsItem.SourceName) ? "Unknown source" : newsItem.SourceName;
        var publishedAt = newsItem.PublishedAt == default
            ? "Not available"
            : $"{newsItem.PublishedAt:MMM dd, yyyy HH:mm} UTC";
        var directionColor = direction.Equals("LONG", StringComparison.OrdinalIgnoreCase) ? "#15803d" : "#b91c1c";
        var directionBackground = direction.Equals("LONG", StringComparison.OrdinalIgnoreCase) ? "#dcfce7" : "#fee2e2";
        var sentimentColor = newsItem.Sentiment.Equals("Positive", StringComparison.OrdinalIgnoreCase) ? "#15803d" : "#b91c1c";
        var sourceLink = string.IsNullOrWhiteSpace(newsItem.SourceUrl)
            ? string.Empty
            : $$"""
              <tr>
                <td style="padding: 20px 32px 28px 32px;">
                  <a href="{{Html(newsItem.SourceUrl)}}"
                     style="display: inline-block; background: #111827; color: #ffffff; text-decoration: none; font-size: 14px; font-weight: 700; padding: 12px 18px; border-radius: 8px;">
                    Read source article
                  </a>
                </td>
              </tr>
              """;

        return $$"""
            <!doctype html>
            <html lang="en">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>MarketSignal Alert</title>
            </head>
            <body style="margin: 0; padding: 0; background: #f3f4f6; font-family: Arial, Helvetica, sans-serif; color: #111827;">
              <div style="display: none; max-height: 0; overflow: hidden; opacity: 0;">
                High-confidence {{direction}} signal for {{Html(asset)}} with {{newsItem.RankingScore:0}}% ranking score.
              </div>

              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background: #f3f4f6; margin: 0; padding: 24px 0;">
                <tr>
                  <td align="center" style="padding: 0 12px;">
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width: 680px; background: #ffffff; border: 1px solid #e5e7eb; border-radius: 12px; overflow: hidden;">
                      <tr>
                        <td style="background: #111827; padding: 22px 32px;">
                          <div style="color: #9ca3af; font-size: 12px; font-weight: 700; letter-spacing: .08em; text-transform: uppercase;">MarketSignal</div>
                          <div style="color: #ffffff; font-size: 24px; line-height: 1.25; font-weight: 700; margin-top: 8px;">Trade Signal Alert</div>
                          <div style="color: #d1d5db; font-size: 14px; line-height: 1.5; margin-top: 8px;">Automated notification for a high-confidence market event.</div>
                        </td>
                      </tr>

                      <tr>
                        <td style="padding: 28px 32px 16px 32px;">
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                            <tr>
                              <td style="vertical-align: top;">
                                <div style="font-size: 13px; color: #6b7280; font-weight: 700; text-transform: uppercase;">{{Html(asset)}}</div>
                                <div style="font-size: 22px; line-height: 1.3; font-weight: 700; color: #111827; margin-top: 6px;">{{Html(headline)}}</div>
                              </td>
                              <td align="right" style="vertical-align: top; white-space: nowrap; padding-left: 16px;">
                                <span style="display: inline-block; background: {{directionBackground}}; color: {{directionColor}}; font-size: 14px; font-weight: 800; padding: 8px 12px; border-radius: 999px;">{{direction}}</span>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <tr>
                        <td style="padding: 0 32px 20px 32px;">
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0">
                            <tr>
                              <td width="50%" style="background: #f9fafb; border: 1px solid #e5e7eb; border-radius: 10px 0 0 10px; padding: 16px;">
                                <div style="font-size: 12px; color: #6b7280; font-weight: 700; text-transform: uppercase;">Ranking Score</div>
                                <div style="font-size: 28px; font-weight: 800; color: #111827; margin-top: 4px;">{{newsItem.RankingScore:0.##}}%</div>
                              </td>
                              <td width="50%" style="background: #f9fafb; border: 1px solid #e5e7eb; border-left: 0; border-radius: 0 10px 10px 0; padding: 16px;">
                                <div style="font-size: 12px; color: #6b7280; font-weight: 700; text-transform: uppercase;">Impact Score</div>
                                <div style="font-size: 28px; font-weight: 800; color: #111827; margin-top: 4px;">{{newsItem.ImpactScore:0.##}}%</div>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <tr>
                        <td style="padding: 0 32px 10px 32px;">
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="border-collapse: collapse;">
                            <tr>
                              <td style="padding: 10px 0; border-top: 1px solid #e5e7eb; color: #6b7280; font-size: 13px; width: 150px;">Sentiment</td>
                              <td style="padding: 10px 0; border-top: 1px solid #e5e7eb; color: {{sentimentColor}}; font-size: 14px; font-weight: 700;">{{Html(newsItem.Sentiment)}}</td>
                            </tr>
                            <tr>
                              <td style="padding: 10px 0; border-top: 1px solid #e5e7eb; color: #6b7280; font-size: 13px;">Category</td>
                              <td style="padding: 10px 0; border-top: 1px solid #e5e7eb; color: #111827; font-size: 14px;">{{Html(category)}}</td>
                            </tr>
                            <tr>
                              <td style="padding: 10px 0; border-top: 1px solid #e5e7eb; color: #6b7280; font-size: 13px;">Source</td>
                              <td style="padding: 10px 0; border-top: 1px solid #e5e7eb; color: #111827; font-size: 14px;">{{Html(source)}}</td>
                            </tr>
                            <tr>
                              <td style="padding: 10px 0; border-top: 1px solid #e5e7eb; color: #6b7280; font-size: 13px;">Published</td>
                              <td style="padding: 10px 0; border-top: 1px solid #e5e7eb; color: #111827; font-size: 14px;">{{Html(publishedAt)}}</td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <tr>
                        <td style="padding: 10px 32px 4px 32px;">
                          <div style="font-size: 15px; font-weight: 700; color: #111827; margin-bottom: 8px;">Summary</div>
                          <div style="font-size: 14px; line-height: 1.65; color: #374151;">{{Html(summary)}}</div>
                        </td>
                      </tr>

                      <tr>
                        <td style="padding: 18px 32px 0 32px;">
                          <div style="background: #fffbeb; border: 1px solid #fde68a; border-radius: 10px; padding: 14px 16px;">
                            <div style="font-size: 14px; font-weight: 700; color: #92400e;">Why this alert was sent</div>
                            <div style="font-size: 13px; line-height: 1.55; color: #78350f; margin-top: 4px;">This item crossed the configured thresholds for ranking score, impact score, sentiment, and freshness.</div>
                          </div>
                        </td>
                      </tr>

                      {{sourceLink}}

                      <tr>
                        <td style="background: #f9fafb; padding: 18px 32px; border-top: 1px solid #e5e7eb;">
                          <div style="font-size: 12px; line-height: 1.6; color: #6b7280;">
                            This is an automated signal notification, not financial advice. Review the original source, market context, risk, and position size before acting on live trades.
                          </div>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }

    private static string GetAssetName(NewsItem newsItem)
    {
        return string.IsNullOrWhiteSpace(newsItem.AssetName)
            ? string.IsNullOrWhiteSpace(newsItem.SourceName) ? "Market" : newsItem.SourceName
            : newsItem.AssetName;
    }

    private static string Html(string? value)
    {
        return WebUtility.HtmlEncode(value ?? string.Empty);
    }

    private static string BuildPayload(NewsItem newsItem, string direction)
    {
        return JsonSerializer.Serialize(new
        {
            newsItemId = newsItem.Id,
            title = newsItem.Title,
            source = newsItem.SourceName,
            asset = newsItem.AssetName,
            category = newsItem.Category,
            sentiment = newsItem.Sentiment,
            direction,
            rankingScore = newsItem.RankingScore,
            impactScore = newsItem.ImpactScore,
            publishedAt = newsItem.PublishedAt,
            sourceUrl = newsItem.SourceUrl
        }, JsonOptions);
    }
}
