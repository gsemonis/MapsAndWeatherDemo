using MapsAndWeatherService.DTOs;
using MapsAndWeatherService.Interfaces;

namespace MapsAndWeatherMVC.MiddleWare
{
    public class RequestLoggerMiddleWare(RequestDelegate next, ILogger<RequestLoggerMiddleWare> logger)
    {
        public async Task InvokeAsync(HttpContext context, ILogService logService)
        {
            if (!logService.IsConfigured)
            {
                await next(context);
                return;
            }

            string? clientIp = context.Connection.RemoteIpAddress?.ToString();
            string path = context.Request.Path;
            string? queryString = context.Request.QueryString.HasValue ? context.Request.QueryString.Value! : null;
            int? statusCode = null;
            try
            {
                await next(context);
                statusCode = context.Response?.StatusCode;
            }
            catch( Exception)
            {
                statusCode = 500;
                throw;
            }
            finally
            {
                LogDTO log = new()
                {
                    ClientIP = clientIp,
                    Path = path,
                    QueryString = queryString,
                    StatusCode = statusCode
                };
                // Send after the response completes so a slow or unreachable Service Bus doesn't hold up the page.
                context.Response.OnCompleted(async () =>
                {
                    try
                    {
                        await logService.EnqueueLogAsync(log);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Could not send the request log to Service Bus");
                    }
                });
            }
        }
    }
}
