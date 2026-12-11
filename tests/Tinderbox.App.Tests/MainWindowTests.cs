using Avalonia.Headless.XUnit;

namespace Tinderbox.App.Tests;

public class MainWindowTests
{
    [AvaloniaFact]
    public void Main_window_opens_with_product_title()
    {
        var window = new MainWindow();
        window.Show();

        Assert.Equal("Tinderbox", window.Title);
        Assert.True(window.IsVisible);
    }
}
