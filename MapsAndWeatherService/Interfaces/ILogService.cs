using MapsAndWeatherService.DTOs;

namespace MapsAndWeatherService.Interfaces
{
    public interface ILogService
    {
        /// <summary>True when Service Bus is configured, so requests are being logged.</summary>
        bool IsConfigured { get; }
        /// <summary>True when a database is configured, so stored logs can be read.</summary>
        bool CanReadLogs { get; }
        Task EnqueueLogAsync(LogDTO logDTO, CancellationToken cancellationToken = default);
        IAsyncEnumerable<LogDTO> GetAllLogsAsync(CancellationToken cancellationToken = default);
        Task<LogDTO?> GetLogAsync(Guid id, CancellationToken cancellationToken = default);
    }
}
