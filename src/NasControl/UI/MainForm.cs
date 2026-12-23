using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Microsoft.Win32;
using NasControl.Localization;
using NasControl.Models;
using NasControl.Services;

namespace NasControl.UI;

public sealed class MainForm : Form
{
    private enum BusyKind { Waking, ShuttingDown }

    /// <summary>A list column. Optional columns can be hidden in Settings → Visible columns.</summary>
    private sealed record ColumnDef(string Key, bool Optional, int Width, Func<string> Header, Func<NasStation, string> Value);

    private static readonly ColumnDef[] AllColumns =
    {
        new("state", false, 190, () => L.ColState, _ => ""), // filled specially (icon + state text)
        new("name", false, 140, () => L.ColName, s => s.Name),
        new("address", true, 200, () => L.ColAddress, s => s.DsmUrl),
        new("mac", true, 130, () => L.ColMac, s => s.Mac.Length > 0 ? s.Mac : "—"),
        new("user", true, 90, () => L.ColUser, s => s.UserName.Length > 0 ? s.UserName : "—"),
    };

    private List<ColumnDef> _visibleColumns = AllColumns.ToList();
    private readonly Dictionary<string, ToolStripMenuItem> _mnuColumnItems = new();
    private readonly ToolStripMenuItem _mnuColumns = new();

    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(15);

    private readonly ListView _list;
    private readonly ImageList _stateImages = new() { ColorDepth = ColorDepth.Depth32Bit };

    // Toolbar
    private readonly ToolStripButton _btnAdd, _btnEdit, _btnRemove, _btnWake, _btnShutdown, _btnRefresh;

    // Menu bar
    private readonly ToolStripMenuItem _mnuApp, _mnuStations, _mnuAdd, _mnuEdit, _mnuRemove, _mnuWake, _mnuShutdown, _mnuRefresh, _mnuUpdates, _mnuExit;
    private readonly ToolStripMenuItem _mnuSettings, _mnuLanguage, _mnuConfirmWake, _mnuConfirmShutdown;
    private readonly Dictionary<string, ToolStripMenuItem> _mnuLanguages = new();
    private readonly ToolStripMenuItem _mnuLanguageWindows = new();
    private readonly ToolStripMenuItem _mnuTheme = new();
    private readonly Dictionary<ThemeMode, ToolStripMenuItem> _mnuThemes = new();

    // List context menu
    private readonly ToolStripMenuItem _ctxAdd, _ctxEdit, _ctxRemove, _ctxWake, _ctxShutdown;

    // Status bar: left = result of the last action (stays until the next one), right = last state check.
    private readonly ToolStripStatusLabel _actionText = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _statusText = new() { TextAlign = ContentAlignment.MiddleRight };
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly CancellationTokenSource _closing = new();

    private readonly Dictionary<Guid, ProbeResult> _states = new();
    private readonly Dictionary<Guid, BusyKind> _busy = new();
    private AppConfig _config = new();
    private bool _refreshing;

    /// <summary>Rebuilds the status bar text in the current language.</summary>
    private Func<string> _status = () => "";

    /// <summary>Rebuilds the last-action text in the current language.</summary>
    private Func<string> _action = () => "";

    public MainForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(760, 380);
        MinimumSize = new Size(560, 260);
        StartPosition = FormStartPosition.CenterScreen;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { /* keep default */ }

        // --- menu bar
        // Shortcut texts are display-only; the keys are handled in ProcessCmdKey.
        _mnuAdd = new ToolStripMenuItem("", null, (_, _) => OnAdd()) { ShortcutKeyDisplayString = "Ins" };
        _mnuEdit = new ToolStripMenuItem("", null, (_, _) => OnEdit()) { ShortcutKeyDisplayString = "Enter" };
        _mnuRemove = new ToolStripMenuItem("", null, (_, _) => OnRemove()) { ShortcutKeyDisplayString = "Del" };
        _mnuWake = new ToolStripMenuItem("", null, (_, _) => OnWake());
        _mnuShutdown = new ToolStripMenuItem("", null, (_, _) => OnShutdown());
        _mnuRefresh = new ToolStripMenuItem("", null, (_, _) => OnRefreshClick()) { ShortcutKeyDisplayString = "F5" };
        _mnuUpdates = new ToolStripMenuItem("", null, (_, _) => OnCheckUpdates());
        _mnuExit = new ToolStripMenuItem("", null, (_, _) => Close());
        _mnuApp = new ToolStripMenuItem();
        _mnuApp.DropDownItems.AddRange(new ToolStripItem[] { _mnuUpdates, new ToolStripSeparator(), _mnuExit });
        // General commands first, then the commands for the selected station (their texts name it).
        _mnuStations = new ToolStripMenuItem();
        _mnuStations.DropDownItems.AddRange(new ToolStripItem[]
        {
            _mnuAdd, _mnuRefresh, new ToolStripSeparator(),
            _mnuWake, _mnuShutdown, new ToolStripSeparator(),
            _mnuEdit, _mnuRemove,
        });
        _mnuStations.DropDownOpening += (_, _) => UpdateButtons();

        // "Use Windows setting" first, then the fixed choices (like the Theme submenu).
        _mnuLanguage = new ToolStripMenuItem();
        _mnuLanguage.DropDownItems.Add(_mnuLanguageWindows);
        _mnuLanguage.DropDownItems.Add(new ToolStripSeparator());
        _mnuLanguageWindows.Click += (_, _) => SetLanguage(null);
        foreach (var language in L.Languages)
        {
            var code = language.Code;
            var item = new ToolStripMenuItem(language.Name, null, (_, _) => SetLanguage(code));
            _mnuLanguages[code] = item;
            _mnuLanguage.DropDownItems.Add(item);
        }
        _mnuConfirmWake = new ToolStripMenuItem("", null, (_, _) => ToggleConfirm(wake: true));
        _mnuConfirmShutdown = new ToolStripMenuItem("", null, (_, _) => ToggleConfirm(wake: false));
        _mnuSettings = new ToolStripMenuItem();
        foreach (var column in AllColumns.Where(c => c.Optional))
        {
            var item = new ToolStripMenuItem("", null, (_, _) => ToggleColumn(column.Key));
            _mnuColumnItems[column.Key] = item;
            _mnuColumns.DropDownItems.Add(item);
        }
        foreach (var mode in Enum.GetValues<ThemeMode>())
        {
            var item = new ToolStripMenuItem("", null, (_, _) => SetTheme(mode));
            _mnuThemes[mode] = item;
            _mnuTheme.DropDownItems.Add(item);
            if (mode == ThemeMode.System)
                _mnuTheme.DropDownItems.Add(new ToolStripSeparator());
        }
        _mnuSettings.DropDownItems.AddRange(new ToolStripItem[]
        {
            _mnuLanguage, _mnuTheme, _mnuColumns, new ToolStripSeparator(), _mnuConfirmWake, _mnuConfirmShutdown,
        });

        var menuBar = new MenuStrip();
        menuBar.Items.AddRange(new ToolStripItem[] { _mnuApp, _mnuStations, _mnuSettings });
        MainMenuStrip = menuBar;

        // --- toolbar
        var tools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(6, 2, 6, 2) };
        _btnAdd = Button(OnAdd);
        _btnEdit = Button(OnEdit);
        _btnRemove = Button(OnRemove);
        _btnWake = Button(OnWake);
        _btnShutdown = Button(OnShutdown);
        _btnRefresh = Button(OnRefreshClick);
        _btnWake.Font = new Font(_btnWake.Font, FontStyle.Bold);
        _btnShutdown.Font = new Font(_btnShutdown.Font, FontStyle.Bold);
        tools.Items.AddRange(new ToolStripItem[]
        {
            _btnAdd, _btnEdit, _btnRemove, new ToolStripSeparator(),
            _btnWake, _btnShutdown, new ToolStripSeparator(), _btnRefresh,
        });

        // --- list
        _list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
            SmallImageList = _stateImages,
        };
        // Owner-drawn so the list can follow the dark theme; in the light theme Windows draws it.
        _list.OwnerDraw = true;
        _list.DrawColumnHeader += DrawListHeader;
        _list.DrawItem += (_, e) => e.DrawDefault = !Theme.Current.IsDark;
        _list.DrawSubItem += DrawListSubItem;
        _list.GotFocus += (_, _) => _list.Invalidate();
        _list.LostFocus += (_, _) => _list.Invalidate();
        _list.SelectedIndexChanged += (_, _) => UpdateButtons();
        _list.DoubleClick += (_, _) => OnEdit();

        _ctxWake = new ToolStripMenuItem("", null, (_, _) => OnWake());
        _ctxShutdown = new ToolStripMenuItem("", null, (_, _) => OnShutdown());
        _ctxEdit = new ToolStripMenuItem("", null, (_, _) => OnEdit());
        _ctxRemove = new ToolStripMenuItem("", null, (_, _) => OnRemove());
        _ctxAdd = new ToolStripMenuItem("", null, (_, _) => OnAdd());
        var context = new ContextMenuStrip();
        context.Items.AddRange(new ToolStripItem[]
        {
            _ctxWake, _ctxShutdown, new ToolStripSeparator(), _ctxEdit, _ctxRemove, new ToolStripSeparator(), _ctxAdd,
        });
        // The context menu acts on the row under the mouse; on an empty area it acts on nothing.
        context.Opening += (_, _) =>
        {
            var hit = _list.HitTest(_list.PointToClient(Cursor.Position)).Item;
            if (hit is null)
                _list.SelectedItems.Clear();
            else
                hit.Selected = true;
            UpdateButtons();
        };
        _list.ContextMenuStrip = context;

        var status = new StatusStrip();
        status.Items.Add(_actionText);
        status.Items.Add(_statusText);
        status.ShowItemToolTips = true;

        // Dock order: last added is docked first (top-most).
        Controls.Add(_list);
        Controls.Add(tools);
        Controls.Add(menuBar);
        Controls.Add(status);
        KeyPreview = true;

        _timer.Interval = (int)RefreshInterval.TotalMilliseconds;
        _timer.Tick += async (_, _) => await RefreshStatesAsync();

        ResumeLayout(false);
        PerformLayout();
    }

    private ToolStripButton Button(Action onClick)
    {
        var b = new ToolStripButton { DisplayStyle = ToolStripItemDisplayStyle.Text, Padding = new Padding(6, 2, 6, 2) };
        b.Click += (_, _) => onClick();
        return b;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        BuildStateImages();

        string? warning = null;
        try
        {
            _config = ConfigStore.Load(out var broken);
            L.Current = L.Resolve(_config.Language);
            if (broken is not null)
                warning = L.ConfigBroken(broken);
        }
        catch (Exception ex)
        {
            L.Current = L.Resolve(null);
            warning = L.ConfigLoadFailed(ex.Message);
        }
        Theme.Mode = Theme.FromCode(_config.Theme);
        Theme.Apply(this);
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        RebuildColumns();
        ApplyTexts();
        RebuildList();
        if (_list.Items.Count > 0)
            _list.Items[0].Selected = true;
        UpdateButtons();
        if (warning is not null)
            ShowWarning(warning);
        _timer.Start();
        _ = RefreshStatesAsync();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _timer.Stop();
        _closing.Cancel();
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        base.OnFormClosing(e);
    }

    /// <summary>Follows a change of the Windows light/dark app mode while the theme is "System".</summary>
    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category != UserPreferenceCategory.General || IsDisposed)
            return;
        BeginInvoke(() =>
        {
            UpdateThemeSystemText();
            if (Theme.Mode == ThemeMode.System)
                ApplyThemeToOpenForms();
        });
    }

    private static void ApplyThemeToOpenForms()
    {
        foreach (Form form in Application.OpenForms)
            Theme.Apply(form);
    }

    private void SetTheme(ThemeMode mode)
    {
        Theme.Mode = mode;
        _config.Theme = Theme.ToCode(mode);
        SaveConfig();
        foreach (var (m, item) in _mnuThemes)
            item.Checked = m == mode;
        ApplyThemeToOpenForms();
    }

    private static readonly Color DarkSelection = Color.FromArgb(0, 95, 184);

    /// <summary>Row cell in the dark theme: state icon in the first column, selection colour, light text.</summary>
    private void DrawListSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        var p = Theme.Current;
        if (!p.IsDark || e.Item is null || e.SubItem is null)
        {
            e.DrawDefault = true;
            return;
        }

        // For column 0 the reported bounds span the whole row; clip them to the column.
        var bounds = e.ColumnIndex == 0
            ? new Rectangle(e.Bounds.X, e.Bounds.Y, _list.Columns[0].Width, e.Bounds.Height)
            : e.Bounds;
        var back = e.Item.Selected ? (_list.Focused ? DarkSelection : p.Hover) : p.Surface;
        using (var brush = new SolidBrush(back))
            e.Graphics.FillRectangle(brush, bounds);

        var textBounds = bounds;
        if (e.ColumnIndex == 0 && _stateImages.Images[e.Item.ImageKey] is { } image)
        {
            var y = bounds.Y + (bounds.Height - image.Height) / 2;
            e.Graphics.DrawImage(image, bounds.X + LogicalToDeviceUnits(2), y);
            textBounds = Rectangle.FromLTRB(bounds.X + image.Width + LogicalToDeviceUnits(4), bounds.Y, bounds.Right, bounds.Bottom);
        }
        textBounds.Inflate(-LogicalToDeviceUnits(3), 0);
        TextRenderer.DrawText(e.Graphics, e.SubItem.Text, _list.Font, textBounds, p.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    /// <summary>Column header in the theme colours (Windows draws the light header itself).</summary>
    private void DrawListHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
    {
        var p = Theme.Current;
        if (!p.IsDark)
        {
            e.DrawDefault = true;
            return;
        }
        using (var back = new SolidBrush(p.Window))
            e.Graphics.FillRectangle(back, e.Bounds);
        using (var line = new Pen(p.Border))
        {
            e.Graphics.DrawLine(line, e.Bounds.Right - 1, e.Bounds.Top + 4, e.Bounds.Right - 1, e.Bounds.Bottom - 5);
            e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        }
        var text = Rectangle.Inflate(e.Bounds, -LogicalToDeviceUnits(6), 0);
        TextRenderer.DrawText(e.Graphics, e.Header?.Text, _list.Font, text, p.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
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

    // ---------------------------------------------------------------- language & settings

    /// <summary>Puts the current-language texts on every control. Safe to call any time.</summary>
    private void ApplyTexts()
    {
        Text = L.AppTitle;

        SetButton(_btnAdd, L.Add, L.AddTip);
        SetButton(_btnRefresh, L.Refresh, L.RefreshTip);
        _btnEdit.Text = L.Edit;
        _btnRemove.Text = L.Remove;
        _btnWake.Text = L.Wake;
        _btnShutdown.Text = L.Shutdown;

        _mnuApp.Text = L.MenuApp;
        _mnuStations.Text = L.MenuStations;
        _mnuAdd.Text = _ctxAdd.Text = L.AddMenu;
        _mnuRefresh.Text = L.RefreshMenu;
        _mnuUpdates.Text = L.MenuUpdates;
        _mnuExit.Text = L.MenuExit;
        _mnuSettings.Text = L.MenuSettings;
        _mnuLanguage.Text = L.MenuLanguage;
        _mnuConfirmWake.Text = L.MenuConfirmWake;
        _mnuConfirmShutdown.Text = L.MenuConfirmShutdown;
        _mnuConfirmWake.Checked = _config.ConfirmWake;
        _mnuConfirmShutdown.Checked = _config.ConfirmShutdown;
        // With "Use Windows setting" only that item is checked; its text shows the language it resolved to.
        var followWindows = !L.IsSupported(_config.Language);
        _mnuLanguageWindows.Checked = followWindows;
        _mnuLanguageWindows.Text = L.FollowWindowsAs(L.Languages.First(l => l.Code == L.Current).Name);
        foreach (var (language, item) in _mnuLanguages)
            item.Checked = !followWindows && language == L.Current;
        _mnuTheme.Text = L.MenuTheme;
        UpdateThemeSystemText();
        _mnuThemes[ThemeMode.Light].Text = L.ThemeLight;
        _mnuThemes[ThemeMode.Dark].Text = L.ThemeDark;
        foreach (var (mode, item) in _mnuThemes)
            item.Checked = mode == Theme.Mode;

        _mnuColumns.Text = L.MenuColumns;
        foreach (var column in AllColumns.Where(c => c.Optional))
        {
            _mnuColumnItems[column.Key].Text = column.Header();
            _mnuColumnItems[column.Key].Checked = !_config.HiddenColumns.Contains(column.Key);
        }
        for (var i = 0; i < _visibleColumns.Count; i++)
            _list.Columns[i].Text = _visibleColumns[i].Header();

        UpdateAllItems();
        UpdateButtons(); // texts naming the selected station
        _statusText.Text = _status();
        _actionText.Text = _actionText.ToolTipText = _action();
    }

    private static void SetButton(ToolStripButton button, string text, string tip)
    {
        button.Text = text;
        button.ToolTipText = tip;
    }

    /// <summary>Theme "Use Windows setting" shows the mode Windows currently uses.</summary>
    private void UpdateThemeSystemText() =>
        _mnuThemes[ThemeMode.System].Text = L.FollowWindowsAs(
            (Theme.SystemUsesDark() ? L.ThemeDark : L.ThemeLight).ToLowerInvariant());

    /// <summary>Switches the language; null = follow the Windows display language.</summary>
    private void SetLanguage(string? code)
    {
        if (code == _config.Language && (code is null || code == L.Current))
            return;
        var previous = _config.Language;
        L.Current = L.Resolve(code);
        _config.Language = code;
        if (!SaveConfig())
            _config.Language = previous; // keep the switch for this run only
        ApplyTexts();
    }

    private void ToggleConfirm(bool wake)
    {
        if (wake)
            _config.ConfirmWake = !_config.ConfirmWake;
        else
            _config.ConfirmShutdown = !_config.ConfirmShutdown;
        SaveConfig();
        _mnuConfirmWake.Checked = _config.ConfirmWake;
        _mnuConfirmShutdown.Checked = _config.ConfirmShutdown;
    }

    private void ToggleColumn(string key)
    {
        if (!_config.HiddenColumns.Remove(key))
            _config.HiddenColumns.Add(key);
        SaveConfig();
        var selected = Selected?.Id;
        RebuildColumns();
        ApplyTexts();
        RebuildList(selected);
    }

    /// <summary>Recreates the ListView columns from the config; the last column fills the remaining width.</summary>
    private void RebuildColumns()
    {
        _visibleColumns = AllColumns.Where(c => !c.Optional || !_config.HiddenColumns.Contains(c.Key)).ToList();
        _list.BeginUpdate();
        _list.Items.Clear();
        _list.Columns.Clear();
        foreach (var column in _visibleColumns)
            _list.Columns.Add(column.Header(), LogicalToDeviceUnits(column.Width));
        _list.EndUpdate();
        FitLastColumn();
    }

    private void FitLastColumn()
    {
        if (_list.Columns.Count == 0)
            return;
        var used = _list.Columns.Cast<ColumnHeader>().Take(_list.Columns.Count - 1).Sum(c => c.Width);
        var last = _list.Columns[^1];
        var minimum = LogicalToDeviceUnits(_visibleColumns[^1].Width);
        last.Width = Math.Max(minimum, _list.ClientSize.Width - used);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_list is not null && _visibleColumns.Count == _list.Columns.Count)
            FitLastColumn();
    }

    /// <summary>Shows the result of an action, prefixed with the time, until the next action.</summary>
    private void SetAction(Func<string> message)
    {
        var time = DateTime.Now;
        _action = () => $"{time:HH:mm}  {message()}";
        _actionText.Text = _actionText.ToolTipText = _action();
    }

    private void SetStatus(Func<string> status)
    {
        _status = status;
        _statusText.Text = status();
    }

    // ---------------------------------------------------------------- list

    private NasState StateOf(NasStation s) =>
        _states.TryGetValue(s.Id, out var r) ? r.State : NasState.Unknown;

    private NasStation? Selected =>
        _list.SelectedItems.Count == 1 ? _list.SelectedItems[0].Tag as NasStation : null;

    private void RebuildList(Guid? select = null)
    {
        var keep = select ?? Selected?.Id;
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var s in _config.Stations)
        {
            var item = new ListViewItem(new string[_visibleColumns.Count]) { Tag = s };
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
            NasState.Running => L.StateRunning,
            NasState.Transitional => L.StateTransitional,
            NasState.Off => L.StateOff,
            _ => L.StateUnknown,
        };
        if (state.NameNotResolved)
            text += $" ({L.NameNotResolved})";
        if (_busy.TryGetValue(s.Id, out var busy))
            text = busy == BusyKind.Waking ? L.BusyWaking : L.BusyShuttingDown;

        item.ImageKey = state.State.ToString();
        for (var i = 0; i < _visibleColumns.Count && i < item.SubItems.Count; i++)
            item.SubItems[i].Text = _visibleColumns[i].Key == "state" ? text : _visibleColumns[i].Value(s);
    }

    private void UpdateButtons()
    {
        var s = Selected;
        var usable = s is not null && !_busy.ContainsKey(s.Id);
        _btnEdit.Enabled = _mnuEdit.Enabled = _ctxEdit.Enabled = usable;
        _btnRemove.Enabled = _mnuRemove.Enabled = _ctxRemove.Enabled = usable;
        _btnWake.Enabled = _mnuWake.Enabled = _ctxWake.Enabled = usable;
        // A station known to be off cannot be shut down (DSM is not there to answer).
        _btnShutdown.Enabled = _mnuShutdown.Enabled = _ctxShutdown.Enabled = usable && StateOf(s!) != NasState.Off;

        // Menu items name the selected station so it is clear what they act on;
        // toolbar buttons keep their short text (no jumping) and name it in the tooltip.
        var name = s is null ? null : MenuName(s.Name);
        _mnuEdit.Text = _ctxEdit.Text = name is null ? L.EditMenu : L.EditMenuNamed(name);
        _mnuRemove.Text = _ctxRemove.Text = name is null ? L.RemoveMenu : L.RemoveMenuNamed(name);
        _mnuWake.Text = _ctxWake.Text = name is null ? L.WakeMenu : L.WakeMenuNamed(name);
        _mnuShutdown.Text = _ctxShutdown.Text = name is null ? L.ShutdownMenu : L.ShutdownMenuNamed(name);
        _btnEdit.ToolTipText = s is null ? L.EditTip : L.EditTipNamed(s.Name);
        _btnRemove.ToolTipText = s is null ? L.RemoveTip : L.RemoveTipNamed(s.Name);
        _btnWake.ToolTipText = s is null ? L.WakeTip : L.WakeTipNamed(s.Name);
        _btnShutdown.ToolTipText = s is null ? L.ShutdownTip : L.ShutdownTipNamed(s.Name);
    }

    public const int MenuNameMaxLength = 30;

    /// <summary>Station name for a menu item: shortened with an ellipsis, '&amp;' kept literal (not a mnemonic).</summary>
    public static string MenuName(string name)
    {
        if (name.Length > MenuNameMaxLength)
            name = name[..(MenuNameMaxLength - 1)].TrimEnd() + "…";
        return name.Replace("&", "&&");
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
        _btnRefresh.Enabled = _mnuRefresh.Enabled = false;
        var previousStatus = _status;
        SetStatus(() => L.StatusChecking);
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
            UpdateButtons(); // Shut down depends on the state
            var time = DateTime.Now;
            var running = results.Count(r => r.Item2.State == NasState.Running);
            var total = results.Length;
            SetStatus(() => L.StatusLastCheck(time, running, total));
        }
        catch (OperationCanceledException)
        {
            // window is closing
        }
        finally
        {
            _refreshing = false;
            if (!IsDisposed)
            {
                _btnRefresh.Enabled = _mnuRefresh.Enabled = true;
                if (_status() == L.StatusChecking)
                    SetStatus(previousStatus);
            }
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
        else
        {
            _config.Stations.Remove(dlg.Result);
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
        if (SaveConfig())
        {
            _states.Remove(s.Id);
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
        if (!Confirm(L.ConfirmRemove(s.Name), L.RemoveCaption, MessageBoxIcon.Question))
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
            ShowError(L.ConfigSaveFailed(ConfigStore.FilePath, ex.Message));
            return false;
        }
    }

    // ---------------------------------------------------------------- wake / shutdown

    private async void OnWake()
    {
        var s = Selected;
        if (s is null || _busy.ContainsKey(s.Id))
            return;
        if (!WakeOnLan.TryParseMac(s.Mac, out var mac))
        {
            ShowWarning(L.NoMac(s.Name));
            return;
        }
        if (!IPAddress.TryParse(s.BroadcastAddress, out var broadcast))
            broadcast = IPAddress.Broadcast;

        var alreadyRunning = _states.TryGetValue(s.Id, out var st) && st.State == NasState.Running;
        if (_config.ConfirmWake &&
            !Confirm(L.ConfirmWake(s.Name, broadcast.ToString(), WakeOnLan.Port, s.Mac, alreadyRunning), L.WakeCaption, MessageBoxIcon.Question))
            return;

        try
        {
            await WakeOnLan.SendAsync(mac, broadcast);
            _busy[s.Id] = BusyKind.Waking;
            UpdateAllItems();
            UpdateButtons();
            var name = s.Name;
            SetAction(() => L.WakeSent(name));
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
        catch (Exception ex)
        {
            ShowError(L.WakeFailed(ex.Message));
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
        switch (StateOf(s))
        {
            case NasState.Off:
                return; // the commands are disabled; this guards the keyboard path
            case NasState.Transitional:
                // Answers ping but the DSM port is closed: starting up or already shutting down.
                ShowWarning(L.ShutdownTransitional(s.Name));
                return;
        }
        if (s.UserName.Length == 0)
        {
            ShowWarning(L.NoUser(s.Name));
            return;
        }
        if (_config.ConfirmShutdown &&
            !Confirm(L.ConfirmShutdown(s.Name, s.Host), L.ShutdownCaption, MessageBoxIcon.Warning))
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
                ShowError(L.PasswordUndecryptable);
                return;
            }
        }
        else
        {
            password = InputDialog.Ask(this, L.PasswordTitle, L.PasswordPrompt(s.UserName, s.Name), secret: true);
            if (password is null)
                return;
        }

        _busy[s.Id] = BusyKind.ShuttingDown;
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
                var otp = InputDialog.Ask(this, L.OtpTitle, L.OtpPrompt(s.UserName), secret: false);
                if (otp is null)
                    return;
                sid = await dsm.LoginAsync(s.UserName, password, otp.Trim(), _closing.Token);
            }

            var confirmed = await dsm.ShutdownAsync(sid, _closing.Token);
            // Success is only reported in the status bar; errors below still open a dialog.
            var name = s.Name;
            SetAction(() => confirmed ? L.ShutdownConfirmed(name) : L.ShutdownUnconfirmed(name));
        }
        catch (OperationCanceledException) when (_closing.IsCancellationRequested)
        {
            // window is closing
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                ShowError(L.ShutdownFailed(s.Name, Describe(ex, dsm.BaseUri)));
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

    private static string Describe(Exception ex, Uri baseUri)
    {
        var server = baseUri.GetLeftPart(UriPartial.Authority);
        return ex switch
        {
            DsmException d => d.Message,
            InvalidDataException d => d.Message,
            HttpRequestException { StatusCode: { } code } => L.HttpStatus(server, (int)code),
            HttpRequestException { InnerException: SocketException { SocketErrorCode: SocketError.ConnectionRefused } } =>
                L.DsmRefused(server),
            HttpRequestException h => L.CannotConnect(server, h.InnerException?.Message ?? h.Message),
            TaskCanceledException => L.Timeout(server),
            _ => ex.Message,
        };
    }

    // ---------------------------------------------------------------- updates

    /// <summary>Asks GitHub for the latest release and offers its page; never downloads anything.</summary>
    private async void OnCheckUpdates()
    {
        _mnuUpdates.Enabled = false;
        try
        {
            var current = UpdateChecker.CurrentVersion;
            var latest = await UpdateChecker.GetLatestVersionAsync(_closing.Token);
            if (IsDisposed)
                return;
            if (latest <= current)
                MessageBox.Show(this, L.UpdateNone(current.ToString()), L.UpdateCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            else if (AskOpenReleasePage(latest, current))
                Process.Start(new ProcessStartInfo(UpdateChecker.ReleasePage) { UseShellExecute = true })?.Dispose();
        }
        catch (OperationCanceledException) when (_closing.IsCancellationRequested)
        {
            // window is closing
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                ShowWarning(L.UpdateFailed(ex switch
                {
                    OperationCanceledException => L.UpdateTimeout,
                    FormatException => L.UpdateBadAnswer,
                    _ => ex.Message,
                }));
        }
        finally
        {
            if (!IsDisposed)
                _mnuUpdates.Enabled = true;
        }
    }

    private bool AskOpenReleasePage(Version latest, Version current)
    {
        var open = new TaskDialogButton(L.UpdateOpenPage);
        var page = new TaskDialogPage
        {
            Caption = L.UpdateCaption,
            Heading = L.UpdateAvailable(latest.ToString()),
            Text = L.UpdateAvailableText(current.ToString()),
            Icon = TaskDialogIcon.Information,
            Buttons = { open, new TaskDialogButton(L.UpdateLater) },
            DefaultButton = open,
            AllowCancel = true,
        };
        return TaskDialog.ShowDialog(this, page) == open;
    }

    // ---------------------------------------------------------------- dialogs

    private bool Confirm(string text, string caption, MessageBoxIcon icon) =>
        MessageBox.Show(this, text, caption, MessageBoxButtons.YesNo, icon, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private void ShowError(string text) =>
        MessageBox.Show(this, text, L.ErrorCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

    private void ShowWarning(string text) =>
        MessageBox.Show(this, text, L.WarningCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
