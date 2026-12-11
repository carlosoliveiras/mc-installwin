using System.Net;
using Tinderbox.Core.Launcher;

namespace Tinderbox.Core.Tests;

internal static class Fixture
{
    public static string PathOf(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    public static string Read(string name) => File.ReadAllText(PathOf(name));
}

/// <summary>A temporary .minecraft folder with the fixture launcher_profiles.json.</summary>
internal sealed class TempMinecraft : IDisposable
{
    public TempMinecraft(bool withProfiles = true)
    {
        Directory = System.IO.Directory.CreateTempSubdirectory("tinderbox-test-").FullName;
        if (withProfiles)
        {
            File.Copy(Fixture.PathOf("launcher_profiles.json"), ProfilesPath);
        }
    }

    public string Directory { get; }

    public string ProfilesPath => Path.Combine(Directory, "launcher_profiles.json");

    public string BackupDirectory => Path.Combine(Directory, "tinderbox-backups");

    public void Dispose() => System.IO.Directory.Delete(Directory, recursive: true);
}

internal sealed class FakeLauncher : ILauncherService
{
    public LauncherStatus Status { get; set; } = LauncherStatus.Installed;

    public Task<LauncherState> GetStateAsync(CancellationToken ct) =>
        Task.FromResult(new LauncherState(Status, null));

    public Task StartAsync(CancellationToken ct) => Task.CompletedTask;
}

internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>Answers requests by URL path. Unknown paths answer 404.</summary>
internal sealed class FakeHttp : HttpMessageHandler
{
    public Dictionary<string, Func<HttpResponseMessage>> Routes { get; } = [];

    public List<HttpRequestMessage> Requests { get; } = [];

    public FakeHttp Json(string path, string body)
    {
        Routes[path] = () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
        return this;
    }

    public FakeHttp Status(string path, HttpStatusCode status)
    {
        Routes[path] = () => new HttpResponseMessage(status);
        return this;
    }

    public FakeHttp Throws(string path)
    {
        Routes[path] = () => throw new HttpRequestException("No such host is known.");
        return this;
    }

    public static FakeHttp FabricMeta() => new FakeHttp()
        .Json("/v2/versions/game", Fixture.Read("fabric-game-versions.json"))
        .Json("/v2/versions/loader/1.21.10", Fixture.Read("fabric-loaders-1.21.10.json"))
        .Json("/v2/versions/loader/1.21.10/0.20.1/profile/json", Fixture.Read("fabric-profile-1.21.10.json"));

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        var route = Routes.GetValueOrDefault(request.RequestUri!.AbsolutePath);
        return Task.FromResult(route is null ? new HttpResponseMessage(HttpStatusCode.NotFound) : route());
    }
}
