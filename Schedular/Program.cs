using Hangfire;
using Schedular.Data;
using Schedular.Repo;
using Schedular.Repositories;
using Schedular.Services;

var builder = WebApplication.CreateBuilder(args);

// Logging & Controllers
builder.ConfigureDateWiseLogging();
builder.Services.AddControllers();

// External HTTP Client
builder.Services.AddHttpClient("OpenSourceApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["SyncSettings:ApiBaseUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Redis Cache
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "SyncService_";
});

// Fault Tolerant
builder.Services.AddHttpClient("OpenSourceApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["SyncSettings:ApiBaseUrl"]!);
    client.Timeout = Timeout.InfiniteTimeSpan; // Let the resilience handler manage timeouts
})
.AddStandardResilienceHandler(options =>
{
    options.Retry.MaxRetryAttempts = 3;
    options.Retry.UseJitter = true;
    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
    options.CircuitBreaker.FailureRatio = 0.5;
    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(10);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(45);
});

// Hangfire
builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHangfireServer();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Application Services
builder.Services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();


builder.Services.AddScoped<IExternalPostRepo, ExternalPostRepo>();
builder.Services.AddScoped<IExternalUserRepo, ExternalUserRepo>();

builder.Services.AddScoped<ITableSyncTask, UsersSyncTask>();
builder.Services.AddScoped<ITableSyncTask, PostsSyncTask>();

builder.Services.AddScoped<IInternalSyncWorker, InternalSyncWorker>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

// HTTP Request Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Schedular sync api v1");
        options.RoutePrefix = "swagger";
    });
    app.UseHangfireDashboard("/hangfire");
}

app.UseCors("AllowAngular");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Schedule Internal Hangfire Jobs via DI (safer than static RecurringJob/BackgroundJob)
using (var scope = app.Services.CreateScope())
{
    var jobConfig = app.Configuration.GetSection("SyncSettings");
    var jobId = jobConfig["JobId"] ?? "sync-external-posts";
    var cron = jobConfig["CronExpression"] ?? "*/5 * * * *";
    var timeZoneId = jobConfig["TimeZoneId"] ?? TimeZoneInfo.Local.Id;
    var runOnStartup = jobConfig.GetValue<bool>("RunOnStartup", true);
    Console.WriteLine(jobId);
    Console.WriteLine(cron);
    Console.WriteLine(timeZoneId);

    var recurringJobManager = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
    recurringJobManager.AddOrUpdate<IInternalSyncWorker>(
        recurringJobId: jobId,
        methodCall: worker => worker.SyncFromExternalApiAsync(CancellationToken.None),
        cronExpression: cron,
        options: new RecurringJobOptions
        {
            TimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId)
        });

    if (runOnStartup)
    {
        var backgroundJobClient = scope.ServiceProvider.GetRequiredService<IBackgroundJobClient>();
        backgroundJobClient.Enqueue<IInternalSyncWorker>(
            worker => worker.SyncFromExternalApiAsync(CancellationToken.None));
    }
}

app.Run();