using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MapsAndWeatherData.Extensions
{
    public static class ConfigurationExtension
    {
        /// <summary>The database connection string, or null when no database is configured.</summary>
        public static string? GetDatabaseConnectionString(this IConfiguration configuration)
        {
            string? connectionString = configuration.GetConnectionString("AZURE_SQL_CONNECTIONSTRING");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                connectionString = Environment.GetEnvironmentVariable("AZURE_SQL_CONNECTIONSTRING");
            }
            return string.IsNullOrWhiteSpace(connectionString) ? null : connectionString;
        }

        public static IServiceCollection AddDataAccess(
            this IServiceCollection services,
            IConfiguration configuration)
        {           
            var connectionString = configuration.GetDatabaseConnectionString() ?? throw new Exception("no connection string for db context found");

            services.AddDbContext<MapsAndWeatherContext>(options =>
                options.UseSqlServer(connectionString, sql => {
                    sql.CommandTimeout(45);
                    sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(5), null);
                }));

            return services;
        }
    }
}
