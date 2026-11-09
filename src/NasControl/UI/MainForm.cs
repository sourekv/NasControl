using System.Drawing.Drawing2D;
using System.Net;
using System.Security.Cryptography;
using NasControl.Models;
using NasControl.Services;

namespace NasControl.UI;

public sealed class MainForm : Form
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(15);

    private readonly ListView _list;
    private readonly ImageList _stateImages = new() { ColorDepth = ColorDepth.Depth32Bit };
    private readonly ToolStripButton _btnAdd, _btnEdit, _btnRemove, _btnWake, _btnShutdown, _btnRefresh;
    private readonly ToolStripMenuItem _miEdit, _miRemove, _miWake, _miShutdown;
    private readonly ToolStripStatusLabel _statusText = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly CancellationTokenSource _closing = new();

    private readonly Dictionary<Guid, ProbeResult> _states = new();
    private readonly Dictionary<Guid, string> _busy = new();
    private AppConfig _config = new();
    private bool _refreshing;

    public MainForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "NAS Control – ovládání Synology NAS";
        ClientSize = new Size(760, 380);
        MinimumSize = new Size(560, 260);
        StartPosition = FormStartPosition.CenterScreen;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { /* keep default */ }

        var tools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(6, 2, 6, 2) };
        _btnAdd = Button("Přidat", "Přidat novou stanici (Ins)", OnAdd);
        _btnEdit = Button("Upravit", "Upravit vybranou stanici (Enter)", OnEdit);
        _btnRemove = Button("Odebrat", "Odebrat vybranou stanici (Del)", OnRemove);
        _btnWake = Button("Zapnout", "Probudit stanici přes Wake-on-LAN", OnWake);
        _btnShutdown = Button("Vypnout", "Vypnout stanici přes DSM", OnShutdown);
        _btnRefresh = Button("Obnovit", "Zjistit stav všech stanic (F5)", OnRefreshClick);
        _btnWake.Font = new Font(_btnWake.Font, FontStyle.Bold);
        _btnShutdown.Font = new Font(_btnShutdown.Font, FontStyle.Bold);
        tools.Items.AddRange(new ToolStripItem[]
        {
            _btnAdd, _btnEdit, _btnRemove, new ToolStripSeparator(),
            _btnWake, _btnShutdown, new ToolStripSeparator(), _btnRefresh,
        });

        _list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
            SmallImageList = _stateImages,
        };
        _list.Columns.Add("Stav");
        _list.Columns.Add("Název");
        _list.Columns.Add("Adresa DSM");
        _list.Columns.Add("MAC adresa");
        _list.Columns.Add("Uživatel");
        _list.SelectedIndexChanged += (_, _) => UpdateButtons();
        _list.DoubleClick += (_, _) => OnEdit();

        var menu = new ContextMenuStrip();
        _miWake = new ToolStripMenuItem("Zapnout", null, (_, _) => OnWake());
        _miShutdown = new ToolStripMenuItem("Vypnout", null, (_, _) => OnShutdown());
        _miEdit = new ToolStripMenuItem("Upravit…", null, (_, _) => OnEdit());
        _miRemove = new ToolStripMenuItem("Odebrat", null, (_, _) => OnRemove());
        menu.Items.AddRange(new ToolStripItem[]
        {
            _miWake, _miShutdown, new ToolStripSeparator(), _miEdit, _miRemove,
            new ToolStripSeparator(), new ToolStripMenuItem("Přidat…", null, (_, _) => OnAdd()),
        });
        _list.ContextMenuStrip = menu;

        var status = new StatusStrip();
        status.Items.Add(_statusText);

        Controls.Add(_list);
        Controls.Add(tools);
        Controls.Add(status);
        KeyPreview = true;

        _timer.Interval = (int)RefreshInterval.TotalMilliseconds;
        _timer.Tick += async (_, _) => await RefreshStatesAsync();

        ResumeLayout(false);
        PerformLayout();
    }

    private ToolStripButton Button(string text, string tip, Action onClick)
    {
        var b = new ToolStripButton(text) { ToolTipText = tip, DisplayStyle = ToolStripItemDisplayStyle.Text, Padding = new Padding(6, 2, 6, 2) };
        b.Click += (_, _) => onClick();
        return b;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        BuildStateImages();
        int[] widths = { 165, 140, 200, 130, 90 };
        for (var i = 0; i < widths.Length; i++)
            _list.Columns[i].Width = LogicalToDeviceUnits(widths[i]);

        try
        {
            _config = ConfigStore.Load(out var broken);
            if (broken is not null)
                ShowWarning($"Konfigurační soubor byl poškozený a nešel načíst.\nByl přejmenován na:\n{broken}");
        }
        catch (Exception ex)
        {
            ShowError($"Konfiguraci se nepodařilo načíst:\n{ex.Message}");
        }

        RebuildList();
        if (_list.Items.Count > 0)
            _list.Items[0].Selected = true;
        UpdateButtons();
        _timer.Start();
        _ = RefreshStatesAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _timer.Stop();
        _closing.Cancel();
        base.OnFormClosing(e);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        BuildStateImages();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.F5: OnRefreshClick(); return true;
            case Keys.Insert: OnAdd(); return true;
            case Keys.Delete when _list.Focused: OnRemove(); return true;
            case Keys.Enter when _list.Focused: OnEdit(); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    // ---------------------------------------------------------------- list

    private NasStation? Selected =>
        _list.SelectedItems.Count == 1 ? _list.SelectedItems[0].Tag as NasStation : null;

    private void RebuildList(Guid? select = null)
    {
        var keep = select ?? Selected?.Id;
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var s in _config.Stations)
        {
            var item = new ListViewItem(new string[5]) { Tag = s };
            FillItem(item);
            _list.Items.Add(item);
            if (s.Id == keep)
                item.Selected = true;
        }
        _list.EndUpdate();
        UpdateButtons();
    }

    private void UpdateAllItems()
    {
        _list.BeginUpdate();
        foreach (ListViewItem item in _list.Items)
            FillItem(item);
        _list.EndUpdate();
    }

    private void FillItem(ListViewItem item)
    {
        var s = (NasStation)item.Tag!;
        var state = _states.TryGetValue(s.Id, out var r) ? r : new ProbeResult(NasState.Unknown);
        var text = state.State switch
        {
            NasState.Running => "Běží",
            NasState.Transitional => "Startuje / vypíná se",
            NasState.Off => "Vypnutá",
            _ => "Zjišťuji…",
        };
        if (state.Detail is not null)
            text += $" ({state.Detail})";
        if (_busy.TryGetValue(s.Id, out var busy))
            text = busy;

        item.ImageKey = state.State.ToString();
        item.SubItems[0].Text = text;
        item.SubItems[1].Text = s.Name;
        item.SubItems[2].Text = s.DsmUrl;
        item.SubItems[3].Text = s.Mac.Length > 0 ? s.Mac : "—";
        item.SubItems[4].Text = s.UserName.Length > 0 ? s.UserName : "—";
    }

    private void UpdateButtons()
    {
        var s = Selected;
        var has = s is not null;
        var busy = has && _busy.ContainsKey(s!.Id);
        _btnEdit.Enabled = _miEdit.Enabled = has && !busy;
        _btnRemove.Enabled = _miRemove.Enabled = has && !busy;
        _btnWake.Enabled = _miWake.Enabled = has && !busy;
        _btnShutdown.Enabled = _miShutdown.Enabled = has && !busy;
    }

    private void BuildStateImages()
    {
        var size = LogicalToDeviceUnits(16);
        _stateImages.Images.Clear();
        _stateImages.ImageSize = new Size(size, size);
        _stateImages.Images.Add(nameof(NasState.Unknown), Dot(size, Color.FromArgb(200, 200, 200)));
        _stateImages.Images.Add(nameof(NasState.Running), Dot(size, Color.FromArgb(46, 160, 67)));
        _stateImages.Images.Add(nameof(NasState.Transitional), Dot(size, Color.FromArgb(230, 150, 20)));
        _stateImages.Images.Add(nameof(NasState.Off), Dot(size, Color.FromArgb(110, 110, 110)));
    }

    private static Bitmap Dot(int size, Color color)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var pad = size / 5f;
        var rect = new RectangleF(pad, pad, size - 2 * pad, size - 2 * pad);
        using var brush = new SolidBrush(color);
        g.FillEllipse(brush, rect);
        using var pen = new Pen(ControlPaint.Dark(color), Math.Max(1f, size / 16f));
        g.DrawEllipse(pen, rect);
        return bmp;
    }

    // ---------------------------------------------------------------- status

    private void OnRefreshClick() => _ = RefreshStatesAsync();

    /// <summary>Probes all stations in parallel; all I/O is async so the window never freezes.</summary>
    private async Task RefreshStatesAsync()
    {
        if (_refreshing || _closing.IsCancellationRequested)
            return;
        _refreshing = true;
        _btnRefresh.Enabled = false;
        _statusText.Text = "Zjišťuji stav stanic…";
        try
        {
            var stations = _config.Stations.ToList();
            var results = await Task.WhenAll(stations.Select(async s =>
                (s.Id, await StatusProbe.ProbeAsync(s, _closing.Token))));
            if (IsDisposed)
                return;
            foreach (var (id, result) in results)
                _states[id] = result;
            UpdateAllItems();
            var running = results.Count(r => r.Item2.State == NasState.Running);
            _statusText.Text = $"Poslední kontrola: {DateTime.Now:HH:mm:ss}   ·   běží {running} z {results.Length}   ·   obnovuje se každých {RefreshInterval.TotalSeconds:0} s";
        }
        catch (OperationCanceledException)
        {
            // window is closing
        }
        finally
        {
            _refreshing = false;
            if (!IsDisposed)
                _btnRefresh.Enabled = true;
        }
    }

    // ---------------------------------------------------------------- add / edit / remove

    private void OnAdd()
    {
        using var dlg = new StationEditForm(null);
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        _config.Stations.Add(dlg.Result);
        if (SaveConfig())
        {
            RebuildList(dlg.Result.Id);
            _ = RefreshStatesAsync();
        }
    }

    private void OnEdit()
    {
        var s = Selected;
        if (s is null || _busy.ContainsKey(s.Id))
            return;
        using var dlg = new StationEditForm(s);
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;
        var index = _config.Stations.IndexOf(s);
        _config.Stations[index] = dlg.Result;
        _states.Remove(s.Id);
        if (SaveConfig())
        {
            RebuildList(s.Id);
            _ = RefreshStatesAsync();
        }
        else
        {
            _config.Stations[index] = s;
        }
    }

    private void OnRemove()
    {
        var s = Selected;
        if (s is null || _busy.ContainsKey(s.Id))
            return;
        if (!Confirm($"Odebrat stanici „{s.Name}“ ze seznamu?\n\nNAS samotný zůstane beze změny.", "Odebrat stanici", MessageBoxIcon.Question))
            return;
        var index = _config.Stations.IndexOf(s);
        _config.Stations.RemoveAt(index);
        if (SaveConfig())
        {
            _states.Remove(s.Id);
            RebuildList();
        }
        else
        {
            _config.Stations.Insert(index, s);
        }
    }

    private bool SaveConfig()
    {
        try
        {
            ConfigStore.Save(_config);
            return true;
        }
        catch (Exception ex)
        {
            ShowError($"Konfiguraci se nepodařilo uložit do\n{ConfigStore.FilePath}\n\n{ex.Message}");
            return false;
        }
    }

    // ---------------------------------------------------------------- wake / shutdown

    private async void OnWake()
    {
        var s = Selected;
        if (s is null)
            return;
        if (!WakeOnLan.TryParseMac(s.Mac, out var mac))
        {
            ShowWarning($"Stanice „{s.Name}“ nemá vyplněnou MAC adresu.\nDoplňte ji v úpravě stanice.");
            return;
        }
        if (!IPAddress.TryParse(s.BroadcastAddress, out var broadcast))
            broadcast = IPAddress.Broadcast;

        var already = _states.TryGetValue(s.Id, out var st) && st.State == NasState.Running
            ? "\n\nPozor: stanice podle posledního zjištění už běží."
            : "";
        if (!Confirm($"Zapnout stanici „{s.Name}“?\n\nNa adresu {broadcast} (UDP port {WakeOnLan.Port}) se odešle paket Wake-on-LAN pro MAC {s.Mac}.{already}",
                "Zapnout NAS", MessageBoxIcon.Question))
            return;

        try
        {
            await WakeOnLan.SendAsync(mac, broadcast);
            _busy[s.Id] = "Probouzím…";
            UpdateAllItems();
            _statusText.Text = $"Paket Wake-on-LAN odeslán na {s.Name}. Start NAS trvá obvykle 1–3 minuty.";
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
        catch (Exception ex)
        {
            ShowError($"Paket Wake-on-LAN se nepodařilo odeslat:\n{ex.Message}");
        }
        finally
        {
            _busy.Remove(s.Id);
            if (!IsDisposed)
            {
                UpdateAllItems();
                UpdateButtons();
            }
        }
        _ = RefreshStatesAsync();
    }

    private async void OnShutdown()
    {
        var s = Selected;
        if (s is null || _busy.ContainsKey(s.Id))
            return;
        if (s.UserName.Length == 0)
        {
            ShowWarning($"Stanice „{s.Name}“ nemá vyplněného uživatele.\nDoplňte účet DSM (člen skupiny administrators) v úpravě stanice.");
            return;
        }
        if (!Confirm($"Opravdu vypnout stanici „{s.Name}“ ({s.Host})?\n\nVšechny služby NAS se ukončí a připojení k němu se přeruší.",
                "Vypnout NAS", MessageBoxIcon.Warning))
            return;

        string? password;
        if (s.HasPassword)
        {
            try
            {
                password = PasswordProtector.Unprotect(s.ProtectedPassword);
            }
            catch (Exception ex) when (ex is CryptographicException or FormatException)
            {
                ShowError("Uložené heslo nejde dešifrovat (konfigurace byla nejspíš vytvořena jiným uživatelem Windows nebo na jiném počítači).\n\nZadejte heslo znovu v úpravě stanice.");
                return;
            }
        }
        else
        {
            password = InputDialog.Ask(this, "Heslo k DSM", $"Heslo účtu „{s.UserName}“ na stanici „{s.Name}“:", secret: true);
            if (password is null)
                return;
        }

        _busy[s.Id] = "Vypínám…";
        UpdateAllItems();
        UpdateButtons();
        using var dsm = new DsmClient(s);
        try
        {
            string sid;
            try
            {
                sid = await dsm.LoginAsync(s.UserName, password, null, _closing.Token);
            }
            catch (DsmException ex) when (ex.Code == 403)
            {
                var otp = InputDialog.Ask(this, "Dvoufázové ověření",
                    $"Účet „{s.UserName}“ má zapnuté dvoufázové ověření.\nZadejte šestimístný kód z ověřovací aplikace:", secret: false);
                if (otp is null)
                    return;
                sid = await dsm.LoginAsync(s.UserName, password, otp.Trim(), _closing.Token);
            }

            var confirmed = await dsm.ShutdownAsync(sid, _closing.Token);
            _statusText.Text = $"Stanice {s.Name} se vypíná.";
            MessageBox.Show(this,
                confirmed
                    ? $"Stanice „{s.Name}“ potvrdila vypnutí. Vypínání trvá obvykle 1–2 minuty."
                    : $"Příkaz k vypnutí byl odeslán, stanice „{s.Name}“ ale neodpověděla.\nVypínání nejspíš už probíhá – sledujte stav v seznamu.",
                "Vypnout NAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (OperationCanceledException) when (_closing.IsCancellationRequested)
        {
            // window is closing
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                ShowError($"Stanici „{s.Name}“ se nepodařilo vypnout.\n\n{Describe(ex, dsm.BaseUri)}");
        }
        finally
        {
            _busy.Remove(s.Id);
            if (!IsDisposed)
            {
                UpdateAllItems();
                UpdateButtons();
            }
        }
        _ = RefreshStatesAsync();
    }

    private static string Describe(Exception ex, Uri baseUri) => ex switch
    {
        DsmException d => d.Message,
        InvalidDataException d => d.Message,
        HttpRequestException { StatusCode: { } code } => $"Server {baseUri.GetLeftPart(UriPartial.Authority)} vrátil HTTP {(int)code}. Zkontrolujte port a HTTPS.",
        HttpRequestException h => $"Nelze se připojit k DSM na {baseUri.GetLeftPart(UriPartial.Authority)}.\n({h.InnerException?.Message ?? h.Message})",
        TaskCanceledException => $"DSM na {baseUri.GetLeftPart(UriPartial.Authority)} neodpověděl včas.",
        _ => ex.Message,
    };

    // ---------------------------------------------------------------- dialogs

    private bool Confirm(string text, string caption, MessageBoxIcon icon) =>
        MessageBox.Show(this, text, caption, MessageBoxButtons.YesNo, icon, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private void ShowError(string text) =>
        MessageBox.Show(this, text, "Chyba", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private void ShowWarning(string text) =>
        MessageBox.Show(this, text, "Upozornění", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
