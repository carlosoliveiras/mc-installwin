namespace Tinderbox.Core.Tests;

public class TinderboxExceptionTests
{
    [Fact]
    public void Message_is_kept_for_the_user()
    {
        var inner = new IOException("disk");
        var ex = new TinderboxException("Close the Minecraft Launcher first.", inner);

        Assert.Equal("Close the Minecraft Launcher first.", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }
}
