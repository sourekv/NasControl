using System.Net;
using System.Net.Sockets;
using NasControl.Localization;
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
    private readonly CheckBox _https = new() { Text = L.UseHttps, AutoSize = true };
    private readonly TextBox _mac = new() { Width = 260, PlaceholderText = L.MacPlaceholder };
    private readonly TextBox _broadcast = new() { Width = 260 };
    private readonly TextBox _user = new() { Width = 260 };
    private readonly TextBox _password = new() { Width = 260, UseSystemPasswordChar = true };
    private readonly CheckBox _clearPassword = new() { Text = L.ClearPassword, AutoSize = true };

    /// <summary>The edited copy; valid after DialogResult.OK.</summary>
    public NasStation Result => _station;

    public StationEditForm(NasStation? existing)
    {
        _station = existing?.Clone() ?? new NasStation();

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = existing is null ? L.EditAddTitle : L.EditEditTitle(existing.Name);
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
                Tag = Theme.HintTag,
                Margin = new Padding(3, 0, 3, 6),
            });
        }

        var portRow = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty, WrapContents = false };
        _https.Margin = new Padding(12, 5, 3, 3);
        portRow.Controls.Add(_port);
        portRow.Controls.Add(_https);

        Row(L.FieldName, _name);
        Row(L.FieldHost, _host);
        Row(L.FieldPort, portRow);
        Row(L.FieldMac, _mac);
        Row(L.FieldBroadcast, _broadcast);
        Hint(L.BroadcastHint);
        Row(L.FieldUser, _user);
        Row(L.FieldPassword, _password);
        if (_station.HasPassword)
        {
            // Show a fixed-length mask instead of the real password (which is never decrypted here).
            // Focusing the field selects the mask, so typing replaces it; untouched = keep stored password.
            SetPasswordMask(true);
            _password.Enter += (_, _) =>
            {
                if (!_passwordEdited)
                    BeginInvoke(_password.SelectAll);
            };
            grid.Controls.Add(new Label());
            grid.Controls.Add(_clearPassword);
            _clearPassword.CheckedChanged += (_, _) =>
            {
                _password.Enabled = !_clearPassword.Checked;
                if (!_passwordEdited)
                    SetPasswordMask(!_clearPassword.Checked);
            };
        }
        _password.TextChanged += (_, _) =>
        {
            if (!_settingMask)
                _passwordEdited = true;
        };

        var ok = new Button { Text = L.Save, AutoSize = true };
        var cancel = new Button { Text = L.Cancel, DialogResult = DialogResult.Cancel, AutoSize = true };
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

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Theme.Apply(this);
    }

    private void OnSave()
    {
        var name = _name.Text.Trim();
        var host = _host.Text.Trim();
        var mac = _mac.Text.Trim();
        var broadcast = _broadcast.Text.Trim();

        if (name.Length == 0)
        {
            Fail(L.ErrName, _name);
            return;
        }
        if (host.Length == 0 || host.Contains(' ') || host.Contains('/'))
        {
            Fail(L.ErrHost, _host);
            return;
        }
        if (mac.Length > 0 && !WakeOnLan.TryParseMac(mac, out _))
        {
            Fail(L.ErrMac, _mac);
            return;
        }
        if (broadcast.Length == 0)
            broadcast = "255.255.255.255";
        if (!IPAddress.TryParse(broadcast, out var bc) || bc.AddressFamily != AddressFamily.InterNetwork)
        {
            Fail(L.ErrBroadcast, _broadcast);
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
        else if (_passwordEdited && _password.Text.Length > 0)
            _station.ProtectedPassword = PasswordProtector.Protect(_password.Text);
        // Mask left untouched, or field emptied: keep the stored password (delete only via the checkbox).

        DialogResult = DialogResult.OK;
        Close();
    }

    private const int MaskLength = 8;
    private bool _passwordEdited;
    private bool _settingMask;

    private void SetPasswordMask(bool show)
    {
        _settingMask = true;
        _password.Text = show ? new string('*', MaskLength) : "";
        _settingMask = false;
    }

    private void Fail(string message, Control focus)
    {
        MessageBox.Show(this, message, L.InvalidCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        focus.Focus();
    }
}
