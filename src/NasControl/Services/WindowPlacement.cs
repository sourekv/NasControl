using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;

namespace NasControl.Services;

/// <summary>
/// Size and position of the main window, kept in window.json. It is a file of its own, so closing
/// the app never rewrites the stations in config.json.
/// </summary>
public sealed record WindowPlacement(double Left, double Top, double Width, double Height, bool Maximized)
{
    /// <summary>Invisible resize border: a window docked to a screen edge reaches this far beyond it.</summary>
    private const double Border = 8;

    public static string FilePath { get; } = Path.Combine(ConfigStore.FolderPath, "window.json");

    /// <summary>Returns null when nothing usable is saved.</summary>
    public static WindowPlacement? Load(string path)
    {
        try
        {
            var saved = JsonSerializer.Deserialize<WindowPlacement>(File.ReadAllText(path), JsonSerializerOptions.Web);
            return saved is { Width: > 0, Height: > 0 } ? saved : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>A failure is ignored: the window then only opens in its previous or default size.</summary>
    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, JsonSerializerOptions.Web));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Restores the saved placement, or sizes the window for the stations; saves it when the window closes.</summary>
    public static void Attach(Window window, int stations)
    {
        if (Load(FilePath) is { } saved)
        {
            var bounds = new Rect(saved.Left, saved.Top,
                Math.Max(saved.Width, window.MinWidth), Math.Max(saved.Height, window.MinHeight));
            bounds = Fit(bounds, NearestWorkArea(bounds));
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            (window.Left, window.Top, window.Width, window.Height) = (bounds.Left, bounds.Top, bounds.Width, bounds.Height);
            if (saved.Maximized)
                window.WindowState = WindowState.Maximized;
        }
        else
        {
            var size = DefaultSize(stations);
            window.Width = Math.Min(size.Width, SystemParameters.WorkArea.Width);
            window.Height = Math.Min(size.Height, SystemParameters.WorkArea.Height);
        }

        window.Closing += (_, _) =>
        {
            var bounds = window.RestoreBounds;
            if (!bounds.IsEmpty)
                new WindowPlacement(bounds.Left, bounds.Top, bounds.Width, bounds.Height,
                    window.WindowState == WindowState.Maximized).Save(FilePath);
        };
    }

    /// <summary>Room for two to four cards side by side and at most two rows.</summary>
    public static Size DefaultSize(int stations)
    {
        var columns = Math.Clamp(stations, 2, 4);
        return new Size(82 + 214 * columns, stations > columns ? 706 : 462);
    }

    /// <summary>Moves, and if needed shrinks, the window so that all of it is on the screen.</summary>
    public static Rect Fit(Rect window, Rect workArea)
    {
        workArea.Inflate(Border, Border);
        var width = Math.Min(window.Width, workArea.Width);
        var height = Math.Min(window.Height, workArea.Height);
        return new Rect(
            Math.Clamp(window.Left, workArea.Left, Math.Max(workArea.Left, workArea.Right - width)),
            Math.Clamp(window.Top, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - height)),
            width, height);
    }

    /// <summary>Work area of the monitor the window is on, or of the nearest one if that monitor is gone.</summary>
    private static Rect NearestWorkArea(Rect window)
    {
        var scale = GetDpiForSystem() / 96.0;
        var rect = new NativeRect
        {
            Left = (int)(window.Left * scale),
            Top = (int)(window.Top * scale),
            Right = (int)(window.Right * scale),
            Bottom = (int)(window.Bottom * scale),
        };
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromRect(ref rect, MonitorDefaultToNearest), ref info))
            return SystemParameters.WorkArea;
        var work = info.Work;
        return new Rect(work.Left / scale, work.Top / scale, (work.Right - work.Left) / scale, (work.Bottom - work.Top) / scale);
    }

    private const uint MonitorDefaultToNearest = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor, Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(ref NativeRect rect, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
}
