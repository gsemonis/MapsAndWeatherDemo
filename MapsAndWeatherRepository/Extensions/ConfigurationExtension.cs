using MapsAndWeatherData.Extensions;
using MapsAndWeatherRepository.Interfaces;
using MapsAndWeatherRepository.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MapsAndWeatherRepository.Extensions
{
    public static class ConfigurationExtension
    {
        public static IServiceCollection ConfigureMapsAndWeatherRepositories(this IServiceCollection services, IConfiguration configuration)
        {
            // The database is optional and only stores request logs. When it isn't configured no
            // ILogRepository is registered, and LogService reports that logs can't be read.
            if (configuration.GetDatabaseConnectionString() is null)
            {
                return services;
            }

            services.AddDataAccess(configuration);
            services.AddScoped<ILogRepository, LogRepository>();
            return services;
        }
    }
}
