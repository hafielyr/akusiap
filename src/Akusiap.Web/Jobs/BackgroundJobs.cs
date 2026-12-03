using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using Akusiap.Application.Abstractions;
using Akusiap.Application.Common;
using Akusiap.Infrastructure.Jobs;

namespace Akusiap.Web.Jobs;

/// <summary><c>Jobs</c>: background work, in-process (CF-01, D-147; replaces Hangfire on PostgreSQL, D-67).</summary>
public sealed class JobsOptions
{
    public const string SectionName = "Jobs";

    /// <summary>Off in tests: no clock, no queue; tests run jobs directly and receipts are sent at once.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// The key the Cloudflare Worker's cron sends to <see cref="BackgroundJobs.TickPath"/> (secret). When set, the app
    /// waits for those ticks; when empty, a clock inside the app ticks every minute (development).
    /// </summary>
    public string TickKey { get; set; } = string.Empty;

    /// <summary>How many minutes one tick covers; the Worker's cron runs this often.</summary>
    public int TickMinutes { get; set; } = 5;
}

/// <summary>A recurring job: its id, its UTC cron schedule and how to run it in a fresh scope.</summary>
public sealed record RecurringJob(string Id, string Cron, Func<IServiceProvider, CancellationToken, Task<int>> Run);

/// <summary>What one job did on a tick.</summary>
public sealed record JobRun(string Id, DateTime Slot, int? Count, string? Error);

public static class BackgroundJobs
{
    public const string TickPath = "/internal/jobs/tick";
    public const string TickKeyHeader = "X-Jobs-Key";

    /// <summary>Every recurring job, with the schedules they had on Hangfire.</summary>
    public static readonly IReadOnlyList<RecurringJob> Recurring =
    [
        new(SweepExpiredAttemptsJob.Id, SweepExpiredAttemptsJob.Cron, (sp, ct) => sp.GetRequiredService<SweepExpiredAttemptsJob>().RunAsync(ct)),
        new(Akusiap.Application.Access.ExpireAccess.Id, Akusiap.Application.Access.ExpireAccess.Cron, (sp, ct) => sp.GetRequiredService<Akusiap.Application.Access.ExpireAccess>().RunAsync(ct)),
        new(Akusiap.Application.Payments.ExpirePendingPayments.Id, Akusiap.Application.Payments.ExpirePendingPayments.Cron, (sp, ct) => sp.GetRequiredService<Akusiap.Application.Payments.ExpirePendingPayments>().RunAsync(ct)),
        new(Payments.RenewalReminderJob.Id, Payments.RenewalReminderJob.Cron, (sp, ct) => sp.GetRequiredService<Payments.RenewalReminderJob>().RunAsync(ct)),
        new(Planning.StudyPlanReminderJob.Id, Planning.StudyPlanReminderJob.Cron, (sp, ct) => sp.GetRequiredService<Planning.StudyPlanReminderJob>().RunAsync(ct)),
        new(Akusiap.Application.Gamification.WeeklyLeaderboardAwards.Id, Akusiap.Application.Gamification.WeeklyLeaderboardAwards.Cron, (sp, ct) => sp.GetRequiredService<Akusiap.Application.Gamification.WeeklyLeaderboardAwards>().RunAsync(ct)),
    ];

    public static JobsOptions Options(IConfiguration configuration) =>
        configuration.GetSection(JobsOptions.SectionName).Get<JobsOptions>() ?? new JobsOptions();

    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JobsOptions>(configuration.GetSection(JobsOptions.SectionName));
        services.AddScoped<Payments.ReceiptJob>();
        services.AddScoped<Payments.RenewalReminderJob>();
        services.AddScoped<Planning.StudyPlanReminderJob>();
        services.AddSingleton<JobRunner>();
        var options = Options(configuration);
        if (!options.Enabled)
        {
            services.AddScoped<IPaymentJobs, Payments.InlinePaymentJobs>();
            return services;
        }

        services.AddSingleton<ReceiptSender>();
        services.AddHostedService(sp => sp.GetRequiredService<ReceiptSender>());
        services.AddSingleton<IPaymentJobs>(sp => sp.GetRequiredService<ReceiptSender>());
        if (string.IsNullOrEmpty(options.TickKey))
        {
            services.AddHostedService<LocalJobClock>();
        }

        return services;
    }

    /// <summary>
    /// <c>POST /internal/jobs/tick</c>: the Worker's cron runs the jobs due in the last <see cref="JobsOptions.TickMinutes"/>
    /// minutes. 404 unless jobs are on and a tick key is set; 401 for a wrong key.
    /// </summary>
    public static WebApplication MapJobTicks(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var options = Options(app.Configuration);
        if (!options.Enabled || string.IsNullOrEmpty(options.TickKey))
        {
            return app;
        }

        var key = Encoding.UTF8.GetBytes(options.TickKey);
        app.MapPost(TickPath, async (HttpContext context, JobRunner runner, IClock clock, CancellationToken cancellationToken) =>
        {
            var sent = Encoding.UTF8.GetBytes(context.Request.Headers[TickKeyHeader].ToString());
            if (!CryptographicOperations.FixedTimeEquals(sent, key))
            {
                return Results.Unauthorized();
            }

            var runs = await runner.RunDueAsync(clock.UtcNow, TimeSpan.FromMinutes(options.TickMinutes), cancellationToken);
            return Results.Ok(runs);
        });
        return app;
    }
}

/// <summary>
/// Runs the recurring jobs whose schedule fired in a window. Each job runs once per firing (a repeated tick is
/// skipped) and never alongside itself, in its own scope; a failing job is logged and the others still run.
/// </summary>
public sealed partial class JobRunner(IServiceScopeFactory scopes, ILogger<JobRunner> logger)
{
    private readonly ConcurrentDictionary<string, DateTime> _lastSlot = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _running = new();

    public async Task<IReadOnlyList<JobRun>> RunDueAsync(DateTime nowUtc, TimeSpan window, CancellationToken cancellationToken)
    {
        var runs = new List<JobRun>();
        foreach (var job in BackgroundJobs.Recurring)
        {
            var slot = CronSchedule.Parse(job.Cron).LastFiring(nowUtc - window, nowUtc);
            if (slot is null || (_lastSlot.TryGetValue(job.Id, out var last) && last >= slot))
            {
                continue;
            }

            var gate = _running.GetOrAdd(job.Id, _ => new SemaphoreSlim(1, 1));
            if (!await gate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
            {
                continue;
            }

            try
            {
                _lastSlot[job.Id] = slot.Value;
                await using var scope = scopes.CreateAsyncScope();
                var count = await job.Run(scope.ServiceProvider, cancellationToken).ConfigureAwait(false);
                LogRan(logger, job.Id, count);
                runs.Add(new JobRun(job.Id, slot.Value, count, null));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogFailed(logger, exception, job.Id);
                runs.Add(new JobRun(job.Id, slot.Value, null, exception.Message));
            }
            finally
            {
                gate.Release();
            }
        }

        return runs;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Job {JobId} handled {Count} item(s).")]
    private static partial void LogRan(ILogger logger, string jobId, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Job {JobId} failed.")]
    private static partial void LogFailed(ILogger logger, Exception exception, string jobId);
}

/// <summary>Development: ticks the <see cref="JobRunner"/> every minute (production waits for the Worker's cron).</summary>
public sealed class LocalJobClock(JobRunner runner, IClock clock) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            await runner.RunDueAsync(clock.UtcNow, TimeSpan.FromMinutes(1), stoppingToken).ConfigureAwait(false);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }
}

/// <summary>
/// Receipts (PAY-07) are sent off the request, so the payment webhook answers at once. Queued in memory: a receipt still
/// waiting when the app stops is not sent (the payment itself is already applied).
/// </summary>
public sealed partial class ReceiptSender(IServiceScopeFactory scopes, ILogger<ReceiptSender> logger) : BackgroundService, IPaymentJobs
{
    private readonly Channel<long> _receipts = Channel.CreateUnbounded<long>();

    public Task QueueReceiptAsync(long paymentId, CancellationToken cancellationToken) =>
        _receipts.Writer.WriteAsync(paymentId, cancellationToken).AsTask();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var paymentId in _receipts.Reader.ReadAllAsync(stoppingToken).ConfigureAwait(false))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<Payments.ReceiptJob>().RunAsync(paymentId, stoppingToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogFailed(logger, exception, paymentId);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The receipt for payment {PaymentId} failed.")]
    private static partial void LogFailed(ILogger logger, Exception exception, long paymentId);
}
