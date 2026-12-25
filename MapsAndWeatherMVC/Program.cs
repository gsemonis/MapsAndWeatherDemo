using MapsAndWeatherMVC.MiddleWare;
using MapsAndWeatherService.Extensions;
using MapsAndWeatherService.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();

// Add services to the container.
builder.Services.ConfigureMapsAndWeatherServices(builder.Configuration);

builder.Services.AddControllersWithViews();
builder.Services.AddApplicationInsightsTelemetry();


var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    ILogService logService = scope.ServiceProvider.GetRequiredService<ILogService>();
    if (!logService.IsConfigured)
    {
        app.Logger.LogWarning("Azure Service Bus is not configured; request logging is disabled");
    }
    if (!logService.CanReadLogs)
    {
        app.Logger.LogWarning("No database is configured; stored request logs can't be read");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();   
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseMiddleware<RequestLoggerMiddleWare>();
// app.UseCors();

//app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");



app.Run();
