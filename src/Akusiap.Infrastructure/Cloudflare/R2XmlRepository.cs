using System.Net;
using System.Net.Http.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace Akusiap.Infrastructure.Cloudflare;

/// <summary>
/// Keeps ASP.NET Core's data-protection keys in Cloudflare R2 under <c>data-protection/</c>, through the Worker's
/// gateway (<c>http://r2.internal/</c>, CF-03, D-151). The container's disk is wiped whenever it restarts; without
/// shared keys every restart or deploy would sign everyone out and break password-reset links. The key ring is read at
/// startup and written only when a key is created (about every 90 days), so the synchronous calls are rare.
/// </summary>
public sealed class R2XmlRepository(HttpClient http, Uri gateway) : IXmlRepository
{
    public const string HttpClientName = "r2";
    public const string Prefix = "data-protection/";

    private readonly Uri _gateway = gateway.AbsoluteUri.EndsWith('/') ? gateway : new Uri(gateway.AbsoluteUri + "/");

    public IReadOnlyCollection<XElement> GetAllElements() => GetAllElementsAsync().GetAwaiter().GetResult();

    public void StoreElement(XElement element, string friendlyName) => StoreElementAsync(element, friendlyName).GetAwaiter().GetResult();

    public async Task<IReadOnlyCollection<XElement>> GetAllElementsAsync()
    {
        var list = await http.GetFromJsonAsync<KeyList>(new Uri(_gateway, "?prefix=" + Uri.EscapeDataString(Prefix))).ConfigureAwait(false);
        var elements = new List<XElement>();
        foreach (var key in list?.Keys ?? [])
        {
            using var response = await http.GetAsync(Address(key)).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                continue;
            }

            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            elements.Add(await XElement.LoadAsync(stream, LoadOptions.None, CancellationToken.None).ConfigureAwait(false));
        }

        return elements;
    }

    public async Task StoreElementAsync(XElement element, string friendlyName)
    {
        ArgumentNullException.ThrowIfNull(element);
        var name = string.IsNullOrWhiteSpace(friendlyName) ? Guid.NewGuid().ToString("N") : friendlyName;
        using var content = new StringContent(element.ToString(SaveOptions.DisableFormatting), System.Text.Encoding.UTF8, "application/xml");
        using var response = await http.PutAsync(Address(Prefix + name + ".xml"), content).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
    }

    private Uri Address(string key) => new(_gateway, string.Join('/', key.Split('/').Select(Uri.EscapeDataString)));

    private sealed record KeyList(IReadOnlyList<string> Keys);
}
