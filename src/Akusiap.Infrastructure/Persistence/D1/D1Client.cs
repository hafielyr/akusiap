using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Akusiap.Infrastructure.Persistence.D1;

/// <summary>One SQL statement with numbered parameters (<c>?1</c>, <c>?2</c> …), as the gateway runs it.</summary>
public sealed record D1Statement(
    [property: JsonPropertyName("sql")] string Sql,
    [property: JsonPropertyName("params")] IReadOnlyList<object?> Params);

/// <summary>Rows of a query: column names, then each row's values by position.</summary>
public sealed record D1Rows(IReadOnlyList<string> Columns, IReadOnlyList<object[]> Rows);

/// <summary>
/// HTTP client for the D1 gateway in the Cloudflare Worker (CF-02, D-148): <c>http://d1.internal/</c> inside the
/// container, or the local test Worker. <c>query</c> returns rows, <c>run</c> returns the changed row count and
/// <c>batch</c> runs statements atomically as one SQLite transaction.
/// </summary>
public sealed class D1Client
{
    public const string HttpClientName = "d1";

    private readonly HttpClient _http;
    private readonly Uri _gateway;

    public D1Client(HttpClient http, Uri gateway)
    {
        ArgumentNullException.ThrowIfNull(gateway);
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _gateway = gateway.AbsoluteUri.EndsWith('/') ? gateway : new Uri(gateway.AbsoluteUri + "/");
    }

    public async Task<D1Rows> QueryAsync(D1Statement statement, CancellationToken cancellationToken)
    {
        using var json = await PostAsync("query", statement, cancellationToken).ConfigureAwait(false);
        var root = json.RootElement;
        var columns = root.GetProperty("columns").EnumerateArray().Select(c => c.GetString() ?? string.Empty).ToList();
        var rows = root.GetProperty("rows").EnumerateArray()
            .Select(row => row.EnumerateArray().Select(D1Values.FromJson).ToArray())
            .ToList();
        return new D1Rows(columns, rows);
    }

    public async Task<int> RunAsync(D1Statement statement, CancellationToken cancellationToken)
    {
        using var json = await PostAsync("run", statement, cancellationToken).ConfigureAwait(false);
        return json.RootElement.GetProperty("changes").GetInt32();
    }

    /// <summary>Runs the statements as one transaction: all of them take effect, or none do.</summary>
    public async Task<IReadOnlyList<int>> BatchAsync(IReadOnlyList<D1Statement> statements, CancellationToken cancellationToken)
    {
        using var json = await PostAsync("batch", new { statements }, cancellationToken).ConfigureAwait(false);
        return [.. json.RootElement.GetProperty("changes").EnumerateArray().Select(c => c.GetInt32())];
    }

    private async Task<JsonDocument> PostAsync(string action, object body, CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await _http.PostAsJsonAsync(new Uri(_gateway, action), body, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new D1Exception($"The D1 gateway at {_gateway} could not be reached: {exception.Message}", exception);
        }

        using (response)
        {
            var text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            JsonDocument? json = null;
            try
            {
                json = JsonDocument.Parse(text);
            }
            catch (JsonException)
            {
                // Not JSON: reported below with the status code.
            }

            if (response.IsSuccessStatusCode && json is not null)
            {
                return json;
            }

            var error = json is not null && json.RootElement.ValueKind == JsonValueKind.Object && json.RootElement.TryGetProperty("error", out var e)
                ? e.GetString()
                : text;
            json?.Dispose();
            throw new D1Exception($"D1 {action} failed ({(int)response.StatusCode}): {error}");
        }
    }
}
