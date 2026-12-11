using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tinderbox.Core.Http;

internal static class TinderboxHttp
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>One shared client per app. Unique User-Agent as Modrinth and Fabric ask.</summary>
    public static HttpClient CreateClient(string appVersion, HttpMessageHandler? handler = null)
    {
        var client = handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: true);
        client.Timeout = Timeout;
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"Tinderbox/{appVersion} (+https://github.com/carlosoliveiras/mc-installwin)");
        return client;
    }

    /// <summary>GET a JSON document. Maps failures to <see cref="TinderboxException"/> with a plain message.</summary>
    public static async Task<JsonNode> GetJsonAsync(HttpClient http, Uri uri, CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new TinderboxException(TinderboxErrorKind.InvalidData, $"{uri.Host} has no data for this request.");
            }

            response.EnsureSuccessStatusCode();
            await using var body = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            return await JsonNode.ParseAsync(body, cancellationToken: ct).ConfigureAwait(false)
                ?? throw new JsonException("Empty JSON document.");
        }
        catch (HttpRequestException ex)
        {
            throw new TinderboxException(TinderboxErrorKind.Network, $"Couldn't reach {uri.Host}. Check your internet connection and try again.", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new TinderboxException(TinderboxErrorKind.Network, $"{uri.Host} did not answer in time. Try again later.", ex);
        }
        catch (JsonException ex)
        {
            throw new TinderboxException(TinderboxErrorKind.InvalidData, $"{uri.Host} sent data Tinderbox does not understand.", ex);
        }
    }
}
