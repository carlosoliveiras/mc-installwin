using Avalonia.Controls;
using Avalonia.Interactivity;
using Tinderbox.App.ViewModels;

namespace Tinderbox.App;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    public MainWindow(MainViewModel viewModel)
        : this() => DataContext = viewModel;

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        // Poll only while the window is open.
        using var polling = new CancellationTokenSource();
        void Stop(object? sender, EventArgs args) => polling.Cancel();
        Closed += Stop;
        try
        {
            await viewModel.RunAsync(polling.Token);
        }
        finally
        {
            Closed -= Stop;
        }
    }
}
