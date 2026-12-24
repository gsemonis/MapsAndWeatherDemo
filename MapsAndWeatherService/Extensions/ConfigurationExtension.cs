using Azure.Identity;
using Azure.Messaging.ServiceBus;
using MapsAndWeatherRepository.Extensions;
using MapsAndWeatherService.Interfaces;
using MapsAndWeatherService.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MapsAndWeatherService.Extensions
{
    internal class ServiceBusOptions
    {
        public string FullyQualifiedNamespace { get; set; } = string.Empty;
        public string QueueName { get; set; } = string.Empty;
    }
    public static class ConfigurationExtension
    {
        public static IServiceCollection ConfigureMapsAndWeatherServices(this IServiceCollection services, IConfiguration configuration)
        {            
            services.ConfigureMapsAndWeatherRepositories(configuration);
            services.AddServiceBusIfConfigured(configuration);
            services.AddScoped<ISettingService, SettingService>();
            services.AddScoped<ILogService, LogService>();

            return services;
        }

        // Service Bus is optional. When it isn't configured no ServiceBusSender is registered,
        // and LogService reports that logging is disabled.
        private static void AddServiceBusIfConfigured(this IServiceCollection services, IConfiguration configuration)
        {
            ServiceBusOptions options = configuration.GetSection("AzureServiceBus").Get<ServiceBusOptions>() ?? new();
            string? connectionString = configuration.GetConnectionString("AZURE_SERVICE_BUS_CONNECTIONSTRING");
            bool hasConnectionString = !string.IsNullOrWhiteSpace(connectionString);

            if (string.IsNullOrWhiteSpace(options.QueueName)
                || (!hasConnectionString && string.IsNullOrWhiteSpace(options.FullyQualifiedNamespace)))
            {
                return;
            }

            ServiceBusClientOptions clientOptions = new()
            {
                TransportType = ServiceBusTransportType.AmqpWebSockets
            };

            // Created here rather than on first use so a malformed setting fails at startup, not on every request.
            // This doesn't connect; the connection is opened by the first message sent.
            ServiceBusClient client = hasConnectionString
                ? new ServiceBusClient(connectionString, clientOptions)
                : new ServiceBusClient(options.FullyQualifiedNamespace, new DefaultAzureCredential(), clientOptions);

            services.AddSingleton(client);
            services.AddSingleton(client.CreateSender(options.QueueName));
        }
    }
}
