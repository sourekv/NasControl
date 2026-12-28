using System.IO;
using System.Windows;
using NasControl.Services;
using Xunit;

namespace NasControl.Tests;

public class WindowPlacementTests
{
    private static readonly Rect Screen = new(0, 0, 1920, 1040);

    [Theory]
    [InlineData(100, 50, 100, 50)]      // on the screen: stays
    [InlineData(-8, 0, -8, 0)]          // docked to the left edge: stays
    [InlineData(2500, 100, 1428, 100)]  // the monitor on the right is gone
    [InlineData(-1500, -900, -8, -8)]   // the monitor on the left is gone
    public void WindowIsKeptOnTheScreen(double left, double top, double expectedLeft, double expectedTop) =>
        Assert.Equal(new Rect(expectedLeft, expectedTop, 500, 400), WindowPlacement.Fit(new Rect(left, top, 500, 400), Screen));

    [Fact]
    public void TooLargeWindowIsShrunk()
    {
        var fitted = WindowPlacement.Fit(new Rect(200, 200, 5000, 3000), Screen);
        Assert.Equal(new Rect(-8, -8, 1936, 1056), fitted);
    }

    [Theory]
    [InlineData(0, 510, 462)]
    [InlineData(2, 510, 462)]
    [InlineData(3, 724, 462)]
    [InlineData(4, 938, 462)]
    [InlineData(5, 938, 706)]
    public void DefaultSizeFollowsTheStations(int stations, double width, double height) =>
        Assert.Equal(new Size(width, height), WindowPlacement.DefaultSize(stations));

    [Fact]
    public void PlacementIsSavedAndLoaded()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "window.json");
        try
        {
            Assert.Null(WindowPlacement.Load(path));
            var placement = new WindowPlacement(-1200.5, 30, 510, 462, true);
            placement.Save(path);
            Assert.Equal(placement, WindowPlacement.Load(path));
            foreach (var bad in new[] { "{ broken", "{}", "null", "" })
            {
                File.WriteAllText(path, bad);
                Assert.Null(WindowPlacement.Load(path));
            }
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }
}
