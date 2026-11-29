using Serilog;
using Serilog.Events;

namespace Schedular.Services;

public static class DateWiseLoggerConfig
{
    public static void ConfigureDateWiseLogging(this WebApplicationBuilder builder)
    {
        var logDir = builder.Configuration["LoggingSettings:LogDirectory"] ?? "Logs";
        var generalPrefix = builder.Configuration["LoggingSettings:GeneralLogPrefix"] ?? "Sync-";
        var errorPrefix = builder.Configuration["LoggingSettings:ErrorLogPrefix"] ?? "Errors-";
        var retainedDays = builder.Configuration.GetValue<int>("LoggingSettings:RetainedFileCountLimit", 30);
        Directory.CreateDirectory(logDir);

        var outputTemplate = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{SourceContext}] {Message:lj} {NewLine}{Exception}";

        Log.Logger = new LoggerConfiguration().MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .MinimumLevel.Override("Hangfire", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.Console(outputTemplate: outputTemplate)
            .WriteTo.File(
                path: Path.Combine(logDir, $"{generalPrefix}.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: retainedDays,
                shared: true,
                outputTemplate: outputTemplate)
            .WriteTo.File(
                path: Path.Combine(logDir, $"{errorPrefix}.log"),
                restrictedToMinimumLevel: LogEventLevel.Warning,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: retainedDays,
                shared: true,
                outputTemplate: outputTemplate
            ).CreateLogger();

        builder.Host.UseSerilog();

    }
}
