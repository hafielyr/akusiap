using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Akusiap.Infrastructure.Cloudflare;

/// <summary>
/// KV and R2 for the app in its Cloudflare container (CF-03, D-151). The Worker passes the gateway addresses as
/// <c>Cache:Gateway</c> and <c>Storage:Gateway</c>; without them (development, tests) the app keeps its in-memory cache
/// and the default key store.
/// </summary>
public static class CloudflareServices
{
    public const string CacheGatewayKey = "Cache:Gateway";
    public const string StorageGatewayKey = "Storage:Gateway";

    /// <summary>The data-protection application name: keys made by one deploy must open cookies made by the last.</summary>
    public const string ApplicationName = "pilarpintar";

    public static IServiceCollection AddCloudflareServices(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddDataProtection().SetApplicationName(ApplicationName);
        if (Gateway(configuration, StorageGatewayKey) is { } storage)
        {
            services.AddHttpClient(R2XmlRepository.HttpClientName);
            services.AddOptions<KeyManagementOptions>()
                .Configure<IHttpClientFactory>((options, clients) =>
                    options.XmlRepository = new R2XmlRepository(clients.CreateClient(R2XmlRepository.HttpClientName), storage));
        }

        if (Gateway(configuration, CacheGatewayKey) is { } cache)
        {
            services.AddHttpClient(KvDistributedCache.HttpClientName);
            services.Replace(ServiceDescriptor.Singleton<IDistributedCache>(sp =>
                new KvDistributedCache(sp.GetRequiredService<IHttpClientFactory>().CreateClient(KvDistributedCache.HttpClientName), cache)));
        }

        return services;
    }

    private static Uri? Gateway(IConfiguration configuration, string key) =>
        configuration[key] is { Length: > 0 } value ? new Uri(value, UriKind.Absolute) : null;
}
