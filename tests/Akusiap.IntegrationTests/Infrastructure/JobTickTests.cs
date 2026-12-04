using System.Net;
using System.Text.Json;
using Akusiap.TestSupport.Database;
using Akusiap.TestSupport.Web;
using Akusiap.Web.Jobs;
using Microsoft.AspNetCore.Hosting;

namespace Akusiap.IntegrationTests.Infrastructure;

/// <summary>
/// CF-01/CF-03 (D-147): in production the Worker's cron calls <c>POST /internal/jobs/tick</c> every 5 minutes with a key
/// only it knows, and the app runs the jobs due in those 5 minutes.
/// </summary>
[Collection(UsesDatabase.Name)]
public sealed class JobTickTests(DatabaseFixture database)
{
    private const string Key = "test-tick-key";

    [Fact]
    public async Task The_tick_runs_the_jobs_due_in_its_window_once_and_only_with_the_key()
    {
        await using var app = new AppFactory(database).WithWebHostBuilder(b => b
            .UseSetting("Jobs:Enabled", "true")
            .UseSetting("Jobs:TickKey", Key));
        using var client = app.CreateClient();

        using var noKey = await client.PostAsync(new Uri(BackgroundJobs.TickPath, UriKind.Relative), null);
        using var wrongKey = await TickAsync(client, "wrong");
        using var first = await TickAsync(client, Key);
        using var repeated = await TickAsync(client, Key);

        Assert.Equal(HttpStatusCode.Unauthorized, noKey.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongKey.StatusCode);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        // TestClock starts at 02:00 UTC: the 5- and 15-minute jobs and the 09:00 WIB renewal reminders are due; the others are not.
        var runs = await RunsAsync(first);
        Assert.Equal(
            [Akusiap.Application.Payments.ExpirePendingPayments.Id, Akusiap.Web.Payments.RenewalReminderJob.Id, SweepExpiredAttemptsJobId],
            runs.Keys.Order(StringComparer.Ordinal));
        Assert.All(runs.Values, error => Assert.Null(error));
        Assert.Empty(await RunsAsync(repeated));
    }

    [Fact]
    public async Task Without_a_tick_key_there_is_no_tick_endpoint()
    {
        await using var app = new AppFactory(database).WithWebHostBuilder(b => b.UseSetting("Jobs:Enabled", "true"));
        using var client = app.CreateClient();

        using var response = await TickAsync(client, Key);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private const string SweepExpiredAttemptsJobId = Akusiap.Infrastructure.Jobs.SweepExpiredAttemptsJob.Id;

    private static async Task<HttpResponseMessage> TickAsync(HttpClient client, string key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(BackgroundJobs.TickPath, UriKind.Relative));
        request.Headers.Add(BackgroundJobs.TickKeyHeader, key);
        return await client.SendAsync(request);
    }

    /// <summary>Job id → error (null when it ran).</summary>
    private static async Task<Dictionary<string, string?>> RunsAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.EnumerateArray().ToDictionary(
            run => run.GetProperty("id").GetString()!,
            run => run.GetProperty("error").GetString());
    }
}
