using System.IO;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NasControl.Models;
using NasControl.Services;
using NasControl.ViewModels;
using NasControl.Views;
using Xunit;

namespace NasControl.Tests;

/// <summary>Own pictures of the stations; the store points to a temporary folder.</summary>
public sealed class PictureTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("NasControlTests").FullName;

    public PictureTests() => PictureStore.Folder = Path.Combine(_folder, "pictures");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>A red picture whose first pixel is transparent.</summary>
    private static BitmapSource Red(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (var i = 4; i < pixels.Length; i += 4)
            (pixels[i + 2], pixels[i + 3]) = (255, 255);
        return BitmapSource.Create(width, height, 300, 300, PixelFormats.Bgra32, null, pixels, width * 4);
    }

    private string Write(BitmapEncoder encoder, BitmapSource picture, BitmapMetadata? metadata = null)
    {
        var path = Path.Combine(_folder, "source");
        encoder.Frames.Add(BitmapFrame.Create(picture, null, metadata, null));
        using var stream = File.Create(path);
        encoder.Save(stream);
        return path;
    }

    private static byte[] PixelAt(BitmapSource picture, int x, int y)
    {
        var pixel = new byte[4];
        picture.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);
        return pixel;
    }

    private static void Choose(StationDialog dialog, string icon) => ((ToggleButton)dialog.FindName(icon)).IsChecked = true;

    private static int StoredFiles() => Directory.Exists(PictureStore.Folder) ? Directory.GetFiles(PictureStore.Folder).Length : 0;

    [Theory]
    [InlineData(800, 400, 320, 160)]
    [InlineData(48, 48, 48, 48)]
    [InlineData(2000, 1, 320, 1)]
    public void LargePictureIsScaledDown(int width, int height, int expectedWidth, int expectedHeight)
    {
        var picture = PictureStore.Import(Write(new PngBitmapEncoder(), Red(width, height)));
        Assert.Equal((expectedWidth, expectedHeight), (picture.PixelWidth, picture.PixelHeight));
        Assert.Equal(96, picture.DpiX);
    }

    [Fact]
    public void PhonePhotoIsTurnedUpright()
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery("/app1/ifd/{ushort=274}", (ushort)6);
        var picture = PictureStore.Import(Write(new JpegBitmapEncoder(), Red(60, 40), metadata));
        Assert.Equal((40, 60), (picture.PixelWidth, picture.PixelHeight));
    }

    [Fact]
    public void GreyKeepsTransparency()
    {
        var grey = PictureStore.ToGrey(Red(4, 4));
        Assert.Equal(0, PixelAt(grey, 0, 0)[3]);
        var pixel = PixelAt(grey, 2, 2);
        Assert.Equal(pixel[0], pixel[2]);
        Assert.Equal(255, pixel[3]);
    }

    [Fact]
    public void MissingDamagedOrOutsideFileMeansNoPicture()
    {
        Directory.CreateDirectory(PictureStore.Folder);
        File.WriteAllText(Path.Combine(PictureStore.Folder, "bad.png"), "no picture");
        Write(new PngBitmapEncoder(), Red(4, 4));
        Assert.Null(PictureStore.Load(null));
        Assert.Null(PictureStore.Load("missing.png"));
        Assert.Null(PictureStore.Load("bad.png"));
        Assert.Null(PictureStore.Load(@"..\source"));
    }

    [Fact]
    public void Dialog_StoresThePictureOnlyOnSave() => WpfHost.Run(() =>
    {
        var path = Write(new PngBitmapEncoder(), Red(64, 64));
        var dialog = new StationDialog(new NasStation { Name = "nas", Host = "nas" });
        Assert.True(dialog.TrySetPicture(path));
        Assert.Equal(0, StoredFiles());
        Assert.True(dialog.TrySave());
        Assert.Equal(1, StoredFiles());
        Assert.NotNull(PictureStore.Load(dialog.Result.Picture));

        // Editing without a change keeps the same file, choosing an icon removes the picture.
        var again = new StationDialog(dialog.Result);
        Assert.True(again.TrySave());
        Assert.Equal(dialog.Result.Picture, again.Result.Picture);
        var remove = new StationDialog(dialog.Result);
        Choose(remove, "FourBays");
        Assert.True(remove.TrySave());
        Assert.Null(remove.Result.Picture);
        Assert.Equal(4, remove.Result.IconBays);
    });

    [Theory]
    [InlineData("OneBay", 1)]
    [InlineData("TwoBays", 2)]
    [InlineData("FourBays", 4)]
    [InlineData("FiveBays", 5)]
    [InlineData("SixBays", 6)]
    [InlineData("EightBays", 8)]
    [InlineData("TwelveBays", 12)]
    public void Dialog_KeepsTheChosenIcon(string icon, int bays) => WpfHost.Run(() =>
    {
        var dialog = new StationDialog(new NasStation { Name = "nas", Host = "nas", IconBays = bays == 2 ? 4 : 2 });
        Choose(dialog, icon);
        Assert.True(dialog.TrySave());
        Assert.Equal(bays, dialog.Result.IconBays);
        Assert.True(((ToggleButton)new StationDialog(dialog.Result).FindName(icon)).IsChecked);
    });

    [Fact]
    public void Dialog_UnknownIconIsShownAsTwoDrives() => WpfHost.Run(() =>
        Assert.True(((ToggleButton)new StationDialog(new NasStation { IconBays = 3 }).FindName("TwoBays")).IsChecked));

    [Fact]
    public void Dialog_RejectsAnotherFile() => WpfHost.Run(() =>
    {
        var path = Path.Combine(_folder, "text.png");
        File.WriteAllText(path, "no picture");
        var dialog = new StationDialog(null);
        Assert.False(dialog.TrySetPicture(path));
        Assert.Equal(Visibility.Visible, ((UIElement)dialog.FindName("ErrorText")).Visibility);
    });

    [Fact]
    public void Card_IsInColourOnlyWhileRunning()
    {
        var station = new NasStation { Name = "nas", Picture = PictureStore.Save(Red(8, 8)) };
        var card = new StationViewModel(station, _ => Task.CompletedTask, _ => { }, _ => { });
        card.ApplyProbe(new ProbeResult(NasState.Running), DateTime.Now);
        Assert.Equal(255, PixelAt(card.Picture!, 4, 4)[2]);
        card.ApplyProbe(new ProbeResult(NasState.Off), DateTime.Now);
        Assert.Equal(76, PixelAt(card.Picture!, 4, 4)[2]);
        PictureStore.Delete(station.Picture);
        Assert.Null(PictureStore.Load(station.Picture));
    }
}
