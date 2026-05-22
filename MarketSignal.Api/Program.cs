using MarketSignal.Api.Configuration;
using MarketSignal.Api.Options;
using MarketSignal.Api.Services;
using MarketSignal.Infrastructure;

DotEnv.Load(Path.Combine(Directory.GetCurrentDirectory(), ".env"));
DotEnv.Load(Path.Combine(Directory.GetCurrentDirectory(), "MarketSignal.Api", ".env"));

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<SignalAlertOptions>(builder.Configuration.GetSection("SignalAlerts"));
builder.Services.AddHttpClient();
builder.Services.AddHostedService<SignalEmailHostedService>();
builder.Services.AddHostedService<NewsCleanupHostedService>();
builder.Services.AddHostedService<MarketSignal.Infrastructure.Services.IngestionSchedulerHostedService>();
builder.Services.AddHostedService<EarningsIngestionHostedService>();
builder.Services.AddHostedService<SourceIngestionHostedService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("web", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("web");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
