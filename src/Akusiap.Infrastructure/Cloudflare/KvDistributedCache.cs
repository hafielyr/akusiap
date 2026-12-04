using System.Net;
using Microsoft.Extensions.Caching.Distributed;

namespace Akusiap.Infrastructure.Cloudflare;

/// <summary>
/// <see cref="IDistributedCache"/> on Cloudflare KV, through the Worker's gateway (<c>http://kv.internal/</c>, CF-03,
/// D-151). KV keeps a value until its absolute expiry; sliding expiry is treated as absolute, and KV's shortest expiry
/// is 60 seconds. Reads right after a write from the same place are consistent, which is all the app needs (one
/// container).
/// </summary>
public sealed class KvDistributedCache(HttpClient http, Uri gateway) : IDistributedCache
{
    public const string HttpClientName = "kv";

    private readonly Uri _gateway = gateway.AbsoluteUri.EndsWith('/') ? gateway : new Uri(gateway.AbsoluteUri + "/");

    public byte[]? Get(string key) => GetAsync(key).GetAwaiter().GetResult();

    public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
    {
        using var response = await http.GetAsync(Address(key), token).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
    }

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => SetAsync(key, value, options).GetAwaiter().GetResult();

    public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(options);
        var ttl = options.AbsoluteExpirationRelativeToNow
            ?? (options.AbsoluteExpiration is { } at ? at - DateTimeOffset.UtcNow : (TimeSpan?)null)
            ?? options.SlidingExpiration;
        var address = Address(key);
        if (ttl is { } t)
        {
            address = new Uri(address + "?ttl=" + Math.Max(60, (long)Math.Ceiling(t.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        using var content = new ByteArrayContent(value);
        using var response = await http.PutAsync(address, content, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
    }

    /// <summary>KV has no sliding expiry; nothing to refresh.</summary>
    public void Refresh(string key)
    {
    }

    public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;

    public void Remove(string key) => RemoveAsync(key).GetAwaiter().GetResult();

    public async Task RemoveAsync(string key, CancellationToken token = default)
    {
        using var response = await http.DeleteAsync(Address(key), token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
    }

    private Uri Address(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        return new Uri(_gateway, Uri.EscapeDataString(key));
    }
}
