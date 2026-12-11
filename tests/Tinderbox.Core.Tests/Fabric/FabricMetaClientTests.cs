using System.Net;
using Tinderbox.Core.Fabric;
using Tinderbox.Core.Http;

namespace Tinderbox.Core.Tests.Fabric;

public sealed class FabricMetaClientTests : IDisposable
{
    private const string ProfilePath = "/v2/versions/loader/1.21.10/0.20.1/profile/json";
    private readonly FakeHttp _http = FakeHttp.FabricMeta();
    private readonly HttpClient _client;
    private readonly FabricMetaClient _meta;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public FabricMetaClientTests()
    {
        _client = TinderboxHttp.CreateClient("0.0.0-test", _http);
        _meta = new FabricMetaClient(_client);
    }

    public void Dispose() => _client.Dispose();

    [Fact]
    public async Task Game_versions_are_stable_and_safe_only()
    {
        var versions = await _meta.GetStableGameVersionsAsync(_ct);

        Assert.Equal(["26.4", "1.21.10", "1.21.9"], versions.Select(v => v.Id));
        Assert.Contains("Tinderbox/0.0.0-test", _http.Requests[0].Headers.UserAgent.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Loader_is_the_first_stable_one()
    {
        Assert.Equal("0.20.1", await _meta.GetStableLoaderAsync("1.21.10", _ct));
    }

    [Fact]
    public async Task No_stable_loader_is_NotSupported()
    {
        _http.Json("/v2/versions/loader/1.21.10", """[{"loader":{"version":"0.20.2-beta.1","stable":false}}]""");

        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _meta.GetStableLoaderAsync("1.21.10", _ct));

        Assert.Equal(TinderboxErrorKind.NotSupported, ex.Kind);
    }

    [Fact]
    public async Task Profile_json_is_accepted_when_id_and_inheritsFrom_match()
    {
        var json = await _meta.GetProfileJsonAsync("1.21.10", "0.20.1", _ct);

        Assert.Equal("fabric-loader-0.20.1-1.21.10", (string?)json["id"]);
        Assert.Equal("net.fabricmc.loader.impl.launch.knot.KnotClient", (string?)json["mainClass"]);
    }

    [Theory]
    [InlineData("""{"id":"fabric-loader-0.20.1-1.21.10","inheritsFrom":"1.21.9"}""")]
    [InlineData("""{"id":"../../evil","inheritsFrom":"1.21.10"}""")]
    [InlineData("""{"id":["fabric-loader-0.20.1-1.21.10"],"inheritsFrom":"1.21.10"}""")]
    [InlineData("""{"inheritsFrom":"1.21.10"}""")]
    [InlineData("""["not","an","object"]""")]
    [InlineData("""{"id":""")]
    public async Task Unexpected_profile_json_is_InvalidData(string body)
    {
        _http.Json(ProfilePath, body);

        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _meta.GetProfileJsonAsync("1.21.10", "0.20.1", _ct));

        Assert.Equal(TinderboxErrorKind.InvalidData, ex.Kind);
    }

    [Theory]
    [InlineData("../x")]
    [InlineData("1.21/..")]
    [InlineData(".hidden")]
    [InlineData("")]
    public async Task Unsafe_game_version_is_rejected_before_any_request(string gameVersion)
    {
        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _meta.GetStableLoaderAsync(gameVersion, _ct));

        Assert.Equal(TinderboxErrorKind.InvalidData, ex.Kind);
        Assert.Empty(_http.Requests);
    }

    [Fact]
    public async Task Unreachable_host_is_Network()
    {
        _http.Throws("/v2/versions/game");

        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _meta.GetStableGameVersionsAsync(_ct));

        Assert.Equal(TinderboxErrorKind.Network, ex.Kind);
        Assert.Contains("meta.fabricmc.net", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Server_error_is_Network()
    {
        _http.Status("/v2/versions/game", HttpStatusCode.BadGateway);

        var ex = await Assert.ThrowsAsync<TinderboxException>(() => _meta.GetStableGameVersionsAsync(_ct));

        Assert.Equal(TinderboxErrorKind.Network, ex.Kind);
    }
}
