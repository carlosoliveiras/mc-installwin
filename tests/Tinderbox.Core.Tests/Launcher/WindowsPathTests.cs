using Tinderbox.Core.Launcher;

namespace Tinderbox.Core.Tests.Launcher;

public class WindowsPathTests
{
    [Theory]
    [InlineData(@"C:\A\B\x.exe", @"C:\A\B", true)]
    [InlineData(@"C:\A\B\x.exe", @"c:\a\b\", true)]
    [InlineData(@"C:/A/B/x.exe", @"C:\A\B", true)]
    [InlineData(@"C:\A\B2\x.exe", @"C:\A\B", false)]
    [InlineData(@"C:\A\B", @"C:\A\B", false)]
    [InlineData(@"C:\A\x.exe", "", false)]
    public void IsInside(string path, string folder, bool expected) =>
        Assert.Equal(expected, WindowsPath.IsInside(path, folder));

    [Theory]
    [InlineData(@"C:\A\B\x.exe", @"C:\A\B")]
    [InlineData("x.exe", "")]
    public void DirectoryOf(string path, string expected) =>
        Assert.Equal(expected, WindowsPath.DirectoryOf(path));
}
