using System.Net;
using System.Net.Sockets;
using NasControl.Models;
using NasControl.Services;

namespace NasControl.UI;

/// <summary>Add / edit dialog for one station.</summary>
public sealed class StationEditForm : Form
{
    private readonly NasStation _station;
    private readonly TextBox _name = new() { Width = 260 };
    private readonly TextBox _host = new() { Width = 260 };
    private readonly NumericUpDown _port = new() { Minimum = 1, Maximum = 65535, Width = 90 };
    private readonly CheckBox _https = new() { Text = "Použít HTTPS", AutoSize = true };
    private readonly TextBox _mac = new() { Width = 260, PlaceholderText = "např. 00:11:32:AB:CD:EF" };
    private readonly TextBox _broadcast = new() { Width = 260 };
    private readonly TextBox _user = new() { Width = 260 };
    private readonly TextBox _password = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly CheckBox _clearPassword = new() { Text = "Smazat uložené heslo", AutoSize = true };

    /// <summary>The edited copy; valid after DialogResult.OK.</summary>
    public NasStation Result => _station;

    public StationEditForm(NasStation? existing)
    {
        _station = existing?.Clone() ?? new NasStation();

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = existing is null ? "Přidat stanici" : $"Upravit stanici – {existing.Name}";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var grid = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            Padding = new Padding(12),
            Dock = DockStyle.Fill,
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        void Row(string label, Control control)
        {
            grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 3) });
            grid.Controls.Add(control);
        }

        void Hint(string text)
        {
            grid.Controls.Add(new Label());
            grid.Controls.Add(new Label
            {
                Text = text,
                AutoSize = true,
                MaximumSize = new Size(260, 0),
                ForeColor = SystemColors.GrayText,
                Margin = new Padding(3, 0, 3, 6),
            });
        }

        var portRow = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty, WrapContents = false };
        _https.Margin = new Padding(12, 5, 3, 3);
        portRow.Controls.Add(_port);
        portRow.Controls.Add(_https);

        Row("Název:", _name);
        Row("IP adresa / hostname:", _host);
        Row("Port DSM:", portRow);
        Row("MAC adresa:", _mac);
        Row("Broadcast adresa:", _broadcast);
        Hint("Pro Wake-on-LAN. Nejspolehlivější je adresa sítě NAS, např. 192.168.1.255.");
        Row("Uživatel:", _user);
        Row("Heslo:", _password);
        if (_station.HasPassword)
        {
            _password.PlaceholderText = "(uloženo – ponechte prázdné)";
            grid.Controls.Add(new Label());
            grid.Controls.Add(_clearPassword);
            _clearPassword.CheckedChanged += (_, _) => _password.Enabled = !_clearPassword.Checked;
        }
        Hint("Heslo se ukládá šifrovaně (Windows DPAPI). Bez uloženého hesla se aplikace zeptá při vypínání.");

        var ok = new Button { Text = "Uložit", AutoSize = true };
        var cancel = new Button { Text = "Zrušit", DialogResult = DialogResult.Cancel, AutoSize = true };
        ok.Click += (_, _) => OnSave();
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 0) };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        grid.Controls.Add(buttons);
        grid.SetColumnSpan(buttons, 2);

        Controls.Add(grid);
        AcceptButton = ok;
        CancelButton = cancel;

        _name.Text = _station.Name;
        _host.Text = _station.Host;
        _port.Value = Math.Clamp(_station.Port, 1, 65535);
        _https.Checked = _station.UseHttps;
        _mac.Text = _station.Mac;
        _broadcast.Text = _station.BroadcastAddress;
        _user.Text = _station.UserName;

        // Follow the DSM defaults when the port was left at the default of the other scheme.
        _https.CheckedChanged += (_, _) =>
        {
            if (_https.Checked && _port.Value == 5000) _port.Value = 5001;
            else if (!_https.Checked && _port.Value == 5001) _port.Value = 5000;
        };

        ResumeLayout(false);
        PerformLayout();
    }

    private void OnSave()
    {
        var name = _name.Text.Trim();
        var host = _host.Text.Trim();
        var mac = _mac.Text.Trim();
        var broadcast = _broadcast.Text.Trim();

        if (name.Length == 0)
        {
            Fail("Vyplňte název stanice.", _name);
            return;
        }
        if (host.Length == 0 || host.Contains(' ') || host.Contains('/'))
        {
            Fail("Vyplňte platnou IP adresu nebo hostname (bez http:// a bez portu).", _host);
            return;
        }
        if (mac.Length > 0 && !WakeOnLan.TryParseMac(mac, out _))
        {
            Fail("MAC adresa musí mít 12 šestnáctkových číslic, např. 00:11:32:AB:CD:EF.", _mac);
            return;
        }
        if (broadcast.Length == 0)
            broadcast = "255.255.255.255";
        if (!IPAddress.TryParse(broadcast, out var bc) || bc.AddressFamily != AddressFamily.InterNetwork)
        {
            Fail("Broadcast adresa musí být IPv4 adresa, např. 192.168.1.255.", _broadcast);
            return;
        }

        _station.Name = name;
        _station.Host = host;
        _station.Port = (int)_port.Value;
        _station.UseHttps = _https.Checked;
        _station.Mac = mac.Length > 0 && WakeOnLan.TryParseMac(mac, out var bytes)
            ? string.Join(':', bytes.Select(b => b.ToString("X2")))
            : "";
        _station.BroadcastAddress = bc.ToString();
        _station.UserName = _user.Text.Trim();

        if (_clearPassword.Checked)
            _station.ProtectedPassword = "";
        else if (_password.Text.Length > 0)
            _station.ProtectedPassword = PasswordProtector.Protect(_password.Text);

        DialogResult = DialogResult.OK;
        Close();
    }

    private void Fail(string message, Control focus)
    {
        MessageBox.Show(this, message, "Neplatný údaj", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        focus.Focus();
    }
}
