using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NasControl.Services;

/// <summary>Pictures of the stations: a scaled-down PNG copy of the chosen file next to config.json.</summary>
public static class PictureStore
{
    /// <summary>Longest side of the stored copy; the card shows about 100 units, so it stays sharp on high DPI.</summary>
    public const int MaxSize = 320;

    public static string Folder { get; set; } = Path.Combine(ConfigStore.FolderPath, "pictures");

    /// <summary>Reads any picture Windows can decode, turned upright and scaled down. Throws when it is not a picture.</summary>
    public static BitmapSource Import(string path)
    {
        using var stream = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        // An .ico holds several sizes, take the largest one.
        BitmapSource picture = decoder.Frames.OrderByDescending(f => f.PixelWidth).First();

        var transform = new TransformGroup();
        var scale = Math.Min(1.0, (double)MaxSize / Math.Max(picture.PixelWidth, picture.PixelHeight));
        transform.Children.Add(new ScaleTransform(
            Math.Max(scale, 1.0 / picture.PixelWidth), Math.Max(scale, 1.0 / picture.PixelHeight)));
        transform.Children.Add(new RotateTransform(Rotation(decoder.Frames[0].Metadata as BitmapMetadata)));
        return Create(new TransformedBitmap(picture, transform), pixels => { });
    }

    /// <summary>Stores the picture under a new name and returns the name.</summary>
    public static string Save(BitmapSource picture)
    {
        Directory.CreateDirectory(Folder);
        var name = $"{Guid.NewGuid():N}.png";
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(picture));
        using var stream = File.Create(PathOf(name));
        encoder.Save(stream);
        return name;
    }

    /// <returns>The stored picture, or null when there is none or the file cannot be read.</returns>
    public static BitmapSource? Load(string? name)
    {
        if (string.IsNullOrEmpty(name))
            return null;
        try
        {
            return Import(PathOf(name));
        }
        catch (Exception)
        {
            return null; // the card falls back to the icon
        }
    }

    /// <summary>Best effort: a file left behind does no harm.</summary>
    public static void Delete(string? name)
    {
        if (string.IsNullOrEmpty(name))
            return;
        try
        {
            File.Delete(PathOf(name));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>The same picture in shades of grey, transparency kept.</summary>
    public static BitmapSource ToGrey(BitmapSource picture) => Create(picture, pixels =>
    {
        for (var i = 0; i < pixels.Length; i += 4)
        {
            var grey = (byte)((pixels[i] * 114 + pixels[i + 1] * 587 + pixels[i + 2] * 299) / 1000);
            pixels[i] = pixels[i + 1] = pixels[i + 2] = grey;
        }
    });

    /// <summary>Only a file name is accepted, so an edited config.json cannot point outside the folder.</summary>
    private static string PathOf(string name) => Path.Combine(Folder, Path.GetFileName(name));

    /// <summary>Copy with 96 DPI and 4 bytes per pixel (B, G, R, A), usable from any thread.</summary>
    private static BitmapSource Create(BitmapSource source, Action<byte[]> change)
    {
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        var stride = converted.PixelWidth * 4;
        var pixels = new byte[stride * converted.PixelHeight];
        converted.CopyPixels(pixels, stride, 0);
        change(pixels);
        var result = BitmapSource.Create(converted.PixelWidth, converted.PixelHeight, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }

    /// <summary>Phone photos are stored sideways with the orientation in EXIF.</summary>
    private static double Rotation(BitmapMetadata? metadata)
    {
        try
        {
            return metadata?.GetQuery("/app1/ifd/{ushort=274}") switch
            {
                (ushort)3 => 180,
                (ushort)6 => 90,
                (ushort)8 => 270,
                _ => 0,
            };
        }
        catch (Exception)
        {
            return 0; // the format has no such metadata
        }
    }
}
