using MarketSignal.Application.Interfaces;
using MarketSignal.Infrastructure.Options;
using MarketSignal.Infrastructure.Persistence;
using MarketSignal.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MarketSignal.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<MongoDbContext>();
        services.Configure<FredOptions>(configuration.GetSection(FredOptions.SectionName));
        services.Configure<SchedulerOptions>(configuration.GetSection(SchedulerOptions.SectionName));
        services.AddScoped<IDashboardQueryService, DashboardQueryService>();
        services.AddScoped<IEconomicCalendarQueryService, EconomicCalendarQueryService>();
        services.AddHttpClient<IFredEconomicCalendarIngestionService, FredEconomicCalendarIngestionService>();

        return services;
    }
}
