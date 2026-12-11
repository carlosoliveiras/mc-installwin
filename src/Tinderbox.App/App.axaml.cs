using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Tinderbox.App.ViewModels;
using Tinderbox.Core;

namespace Tinderbox.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // shortcut: replace UnwiredCore with CoreServices.Create(...) when Backend 3.4/3.5 merge.
            var core = new UnwiredCore();
            desktop.MainWindow = new MainWindow(new MainViewModel(core, core));
        }

        base.OnFrameworkInitializationCompleted();
    }
}
