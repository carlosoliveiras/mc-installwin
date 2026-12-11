using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Tinderbox.App.ViewModels;
using Tinderbox.Core;
using Tinderbox.Core.Fabric;
using Tinderbox.Core.Launcher;

namespace Tinderbox.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            ILauncherService launcher;
            IFabricService fabric;
            if (OperatingSystem.IsWindows())
            {
                var version = typeof(App).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
                var core = CoreServices.Create(new CoreOptions { AppVersion = version });
                desktop.Exit += (_, _) => core.Dispose();
                launcher = core.Launcher;
                fabric = core.Fabric;
            }
            else
            {
                var stub = new UnwiredCore();
                launcher = stub;
                fabric = stub;
            }

            desktop.MainWindow = new MainWindow(new MainViewModel(launcher, fabric));
        }

        base.OnFrameworkInitializationCompleted();
    }
}
