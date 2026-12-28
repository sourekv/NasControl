using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using NasControl.Localization;
using NasControl.Models;
using NasControl.Services;

namespace NasControl.Views;

/// <summary>Add / edit dialog for one station.</summary>
public partial class StationDialog : Window
{
    private const int MaskLength = 8;
    private bool _passwordEdited;
    private bool _settingMask;
    private BitmapSource? _picture;
    private bool _pictureChanged;
    private bool _showingPicture;
    private int _bays;

    public StationDialog(NasStation? existing)
    {
        InitializeComponent();
        Result = existing?.Clone() ?? new NasStation();
        Title = Heading.Text = existing is null ? L.EditAddTitle : L.EditEditTitle(existing.Name);

        NameBox.Text = Result.Name;
        HostBox.Text = Result.Host;
        PortBox.Text = Result.Port.ToString(CultureInfo.InvariantCulture);
        HttpsBox.IsChecked = Result.UseHttps;
        MacBox.Text = Result.Mac;
        BroadcastBox.Text = Result.BroadcastAddress;
        UserBox.Text = Result.UserName;

        // A stored password is shown as a fixed-length mask (it is never decrypted here).
        ClearBox.Visibility = Result.HasPassword ? Visibility.Visible : Visibility.Collapsed;
        if (Result.HasPassword)
            SetPasswordMask(true);

        _bays = Result.IconBays;
        ShowPicture(PictureStore.Load(Result.Picture));

        Loaded += (_, _) => NameBox.Focus();
    }

    /// <summary>The edited copy; valid after <see cref="TrySave"/> succeeded.</summary>
    public NasStation Result { get; }

    /// <summary>Checks the fields and writes them to <see cref="Result"/>; shows the first problem in the dialog.</summary>
    public bool TrySave()
    {
        var name = NameBox.Text.Trim();
        var host = HostBox.Text.Trim();
        var mac = MacBox.Text.Trim();
        var broadcast = BroadcastBox.Text.Trim();
        var macBytes = Array.Empty<byte>();

        if (name.Length == 0)
            return Fail(L.ErrName, NameBox);
        if (host.Length == 0 || host.Contains(' ') || host.Contains('/'))
            return Fail(L.ErrHost, HostBox);
        if (!int.TryParse(PortBox.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port is < 1 or > 65535)
            return Fail(L.ErrPort, PortBox);
        if (mac.Length > 0 && !WakeOnLan.TryParseMac(mac, out macBytes))
            return Fail(L.ErrMac, MacBox);
        if (broadcast.Length == 0)
            broadcast = "255.255.255.255";
        if (!IPAddress.TryParse(broadcast, out var address) || address.AddressFamily != AddressFamily.InterNetwork)
            return Fail(L.ErrBroadcast, BroadcastBox);

        Result.Name = name;
        Result.Host = host;
        Result.Port = port;
        Result.UseHttps = HttpsBox.IsChecked == true;
        Result.Mac = string.Join(':', macBytes.Select(b => b.ToString("X2")));
        Result.BroadcastAddress = address.ToString();
        Result.UserName = UserBox.Text.Trim();
        Result.IconBays = _bays;

        if (ClearBox.IsChecked == true)
            Result.ProtectedPassword = "";
        else if (_passwordEdited && PasswordBox.Password.Length > 0)
            Result.ProtectedPassword = PasswordProtector.Protect(PasswordBox.Password);
        // Mask left untouched, or field emptied: keep the stored password (delete only via the check box).

        // The previous file is deleted by the caller, after the configuration is saved.
        if (_pictureChanged)
        {
            try
            {
                Result.Picture = _picture is null ? null : PictureStore.Save(_picture);
            }
            catch (Exception ex)
            {
                return Fail(L.ErrPictureSave(ex.Message), ChooseButton);
            }
        }
        return true;
    }

    private bool Fail(string message, Control field)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
        field.Focus();
        return false;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (TrySave())
            DialogResult = true;
    }

    /// <summary>Takes over a picture file; false (with a message in the dialog) when it is not a picture.</summary>
    public bool TrySetPicture(string path)
    {
        try
        {
            ShowPicture(PictureStore.Import(path));
        }
        catch (Exception)
        {
            return Fail(L.ErrPicture, ChooseButton);
        }
        _pictureChanged = true;
        ErrorText.Visibility = Visibility.Collapsed;
        return true;
    }

    private Dictionary<int, RadioButton> IconTiles => new()
    {
        [1] = OneBay,
        [2] = TwoBays,
        [4] = FourBays,
        [5] = FiveBays,
        [6] = SixBays,
        [8] = EightBays,
        [12] = TwelveBays,
    };

    private void ShowPicture(BitmapSource? picture)
    {
        _picture = picture;
        PictureImage.Source = picture;
        PictureFrame.Visibility = picture is null ? Visibility.Collapsed : Visibility.Visible;
        NoPicture.Visibility = picture is null ? Visibility.Visible : Visibility.Collapsed;
        var tile = IconTiles.GetValueOrDefault(_bays, TwoBays);
        var icon = (System.Windows.Shapes.Path)tile.Content;
        (NoPicture.Width, NoPicture.Height, NoPicture.Data) = (icon.Width, icon.Height, icon.Data);
        _showingPicture = true;
        foreach (var t in IconTiles.Values)
            t.IsChecked = picture is null && t == tile;
        _showingPicture = false;
    }

    private void ChoosePicture_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = $"{L.PictureFiles}|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico" };
        if (dialog.ShowDialog(this) == true)
            TrySetPicture(dialog.FileName);
    }

    /// <summary>Choosing an icon also takes the picture away.</summary>
    private void Icon_Checked(object sender, RoutedEventArgs e)
    {
        if (_showingPicture)
            return;
        _bays = IconTiles.First(t => t.Value == sender).Key;
        _pictureChanged |= _picture is not null;
        ShowPicture(null);
    }

    /// <summary>Follows the DSM defaults when the port was left at the default of the other scheme.</summary>
    private void Https_Click(object sender, RoutedEventArgs e)
    {
        if (HttpsBox.IsChecked == true && PortBox.Text.Trim() == "5000")
            PortBox.Text = "5001";
        else if (HttpsBox.IsChecked == false && PortBox.Text.Trim() == "5001")
            PortBox.Text = "5000";
    }

    /// <summary>Focusing the field selects the mask, so typing replaces it.</summary>
    private void Password_GotFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!_passwordEdited)
            Dispatcher.BeginInvoke(PasswordBox.SelectAll);
    }

    private void Password_Changed(object sender, RoutedEventArgs e)
    {
        if (!_settingMask)
            _passwordEdited = true;
    }

    private void Clear_Changed(object sender, RoutedEventArgs e)
    {
        var clear = ClearBox.IsChecked == true;
        PasswordBox.IsEnabled = !clear;
        if (!_passwordEdited)
            SetPasswordMask(!clear);
    }

    private void SetPasswordMask(bool show)
    {
        _settingMask = true;
        PasswordBox.Password = show ? new string('*', MaskLength) : "";
        _settingMask = false;
    }
}
