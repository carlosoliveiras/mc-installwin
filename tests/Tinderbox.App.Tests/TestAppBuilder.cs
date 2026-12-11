using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(Tinderbox.App.Tests.TestAppBuilder))]

namespace Tinderbox.App.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
