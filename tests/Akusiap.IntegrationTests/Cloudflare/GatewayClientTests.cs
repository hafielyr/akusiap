using System.Text;
using System.Xml.Linq;
using Akusiap.Infrastructure.Cloudflare;
using Akusiap.TestSupport.Database;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;

namespace Akusiap.IntegrationTests.Cloudflare;

/// <summary>
/// CF-03 (D-151): the KV cache and the R2 key store against the Worker's real gateways. They need the local gateway
/// test Worker, so they run in <c>tools/d1-test.sh</c> (CI step "on a local D1") and do nothing in a plain SQLite run.
/// </summary>
public sealed class GatewayClientTests : IDisposable
{
    private readonly HttpClient _http = new();

    /// <summary>The test Worker's base address, from the D1 gateway the run uses (<c>…/d1/</c> → <c>…/</c>).</summary>
    private static Uri? TestWorker =>
        Environment.GetEnvironmentVariable(DatabaseFixture.D1GatewayVariable) is { Length: > 0 } d1 ? new Uri(new Uri(d1), "../") : null;

    [Fact]
    public async Task The_kv_cache_keeps_a_value_until_it_is_removed()
    {
        if (TestWorker is not { } worker)
        {
            return;
        }

        var cache = new KvDistributedCache(_http, new Uri(worker, "kv/"));
        var key = $"question-import:{Guid.NewGuid():N}";

        await cache.SetAsync(key, Encoding.UTF8.GetBytes("pratinjau"), new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30) });
        var stored = await cache.GetAsync(key);
        await cache.RemoveAsync(key);

        Assert.Equal("pratinjau", Encoding.UTF8.GetString(stored!));
        Assert.Null(await cache.GetAsync(key));
    }

    [Fact]
    public async Task Cookies_protected_before_a_restart_open_after_it_with_keys_in_r2()
    {
        if (TestWorker is not { } worker)
        {
            return;
        }

        var storage = new Uri(worker, "r2/");
        var before = Provider(storage);
        var cookie = before.CreateProtector("Identity.Application").Protect("signed-in");

        // A new container starts with an empty disk: a fresh provider that only has R2.
        var after = Provider(storage);

        Assert.Equal("signed-in", after.CreateProtector("Identity.Application").Unprotect(cookie));
        var keys = await new R2XmlRepository(_http, storage).GetAllElementsAsync();
        Assert.Contains(keys, k => k.Name == XName.Get("key"));
    }

    public void Dispose() => _http.Dispose();

    private IDataProtectionProvider Provider(Uri storage)
    {
        var services = new ServiceCollection();
        services.AddDataProtection().SetApplicationName(CloudflareServices.ApplicationName);
        services.Configure<KeyManagementOptions>(options => options.XmlRepository = new R2XmlRepository(_http, storage));
        return services.BuildServiceProvider().GetRequiredService<IDataProtectionProvider>();
    }
}
