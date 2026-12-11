using System.Text.Json.Nodes;
using Tinderbox.Core.Http;

namespace Tinderbox.Core.Fabric;

/// <summary>Client for https://meta.fabricmc.net/v2.</summary>
internal sealed class FabricMetaClient(HttpClient http)
{
    private static readonly Uri BaseUri = new("https://meta.fabricmc.net/v2/");

    /// <summary>Stable game versions, in Fabric Meta order (newest first).</summary>
    public async Task<IReadOnlyList<GameVersion>> GetStableGameVersionsAsync(CancellationToken ct)
    {
        var node = await TinderboxHttp.GetJsonAsync(http, new Uri(BaseUri, "versions/game"), ct).ConfigureAwait(false);
        var list = new List<GameVersion>();
        foreach (var item in AsArray(node))
        {
            var id = item?["version"]?.GetValueKind() == System.Text.Json.JsonValueKind.String ? (string?)item["version"] : null;
            var stable = item?["stable"]?.GetValueKind() == System.Text.Json.JsonValueKind.True;
            if (stable && MinecraftVersionId.IsSafe(id))
            {
                list.Add(new GameVersion(id!, true));
            }
        }

        return list;
    }

    /// <summary>Newest stable loader for this game version (first stable entry, as the reference does).</summary>
    public async Task<string> GetStableLoaderAsync(string gameVersion, CancellationToken ct)
    {
        MinecraftVersionId.EnsureSafe(gameVersion, "Minecraft version");
        var node = await TinderboxHttp.GetJsonAsync(http, new Uri(BaseUri, $"versions/loader/{Uri.EscapeDataString(gameVersion)}"), ct).ConfigureAwait(false);
        foreach (var item in AsArray(node))
        {
            var loader = item?["loader"];
            if (loader?["stable"]?.GetValueKind() == System.Text.Json.JsonValueKind.True
                && loader["version"]?.GetValueKind() == System.Text.Json.JsonValueKind.String)
            {
                var version = (string)loader["version"]!;
                MinecraftVersionId.EnsureSafe(version, "Fabric Loader version");
                return version;
            }
        }

        throw new TinderboxException(TinderboxErrorKind.NotSupported, $"Fabric has no stable loader for Minecraft {gameVersion} yet.");
    }

    /// <summary>
    /// The launcher version JSON. Rejected unless id == "fabric-loader-{loader}-{game}" and inheritsFrom == game,
    /// because the id becomes a folder name and the launcher resolves inheritsFrom.
    /// </summary>
    public async Task<JsonObject> GetProfileJsonAsync(string gameVersion, string loaderVersion, CancellationToken ct)
    {
        MinecraftVersionId.EnsureSafe(gameVersion, "Minecraft version");
        MinecraftVersionId.EnsureSafe(loaderVersion, "Fabric Loader version");
        var uri = new Uri(BaseUri, $"versions/loader/{Uri.EscapeDataString(gameVersion)}/{Uri.EscapeDataString(loaderVersion)}/profile/json");
        var node = await TinderboxHttp.GetJsonAsync(http, uri, ct).ConfigureAwait(false);

        if (node is not JsonObject json
            || !IsString(json["id"], FabricVersionId.For(loaderVersion, gameVersion))
            || !IsString(json["inheritsFrom"], gameVersion))
        {
            throw new TinderboxException(TinderboxErrorKind.InvalidData, "Fabric sent an unexpected version file. Nothing was changed.");
        }

        return json;
    }

    private static JsonArray AsArray(JsonNode node) =>
        node as JsonArray ?? throw new TinderboxException(TinderboxErrorKind.InvalidData, "meta.fabricmc.net sent data Tinderbox does not understand.");

    private static bool IsString(JsonNode? node, string expected) =>
        node?.GetValueKind() == System.Text.Json.JsonValueKind.String && (string?)node == expected;
}
