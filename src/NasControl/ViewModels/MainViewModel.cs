using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Windows.Input;
using System.Windows.Threading;
using NasControl.Localization;
using NasControl.Models;
using NasControl.Services;

namespace NasControl.ViewModels;

/// <summary>Everything the main window asks the user; implemented by Views/Dialogs.cs.</summary>
public interface IDialogs
{
    /// <summary>Question with an action button (named by <paramref name="action"/>) and a way back.</summary>
    bool Confirm(string caption, string text, string action);
    bool OfferUpdate(string heading, string text);
    void Inform(string caption, string text);
    void Warn(string text);
    void Error(string text);

    /// <returns>The edited copy (a new station for null), or null when cancelled.</returns>
    NasStation? EditStation(NasStation? station);

    /// <returns>Entered text, or null when cancelled.</returns>
    string? Ask(string title, string prompt, bool secret);
}

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(15);

    private readonly AppConfig _config;
    private readonly IDialogs _dialogs;
    private readonly DispatcherTimer _timer = new() { Interval = RefreshInterval };
    private readonly CancellationTokenSource _closing = new();
    private bool _refreshing;
    private bool _checkingUpdates;

    // Rebuilt in the current language on every read.
    private Func<string> _status = () => "";
    private Func<string> _action = () => "";

    public MainViewModel(AppConfig config, IDialogs dialogs)
    {
        _config = config;
        _dialogs = dialogs;
        foreach (var station in config.Stations)
            Stations.Add(CreateCard(station));

        LanguageOptions = new[]
            {
                new MenuOption(null, () => L.FollowWindowsAs(L.Languages.First(l => l.Code == L.Resolve(null)).Name), SetLanguage),
                MenuOption.Separator(),
            }
            .Concat(L.Languages.Select(l => new MenuOption(l.Code, () => l.Name, SetLanguage)))
            .ToList();
        ThemeOptions = new[]
        {
            new MenuOption(null, () => L.FollowWindowsAs((ThemeManager.ReadSystemIsDark() ? L.ThemeDark : L.ThemeLight).ToLowerInvariant()), SetTheme),
            MenuOption.Separator(),
            new MenuOption(ThemeManager.LightCode, () => L.ThemeLight, SetTheme),
            new MenuOption(ThemeManager.DarkCode, () => L.ThemeDark, SetTheme),
        };
        MarkSelectedOptions();

        AddCommand = new RelayCommand(Add);
        RefreshCommand = new RelayCommand(RefreshAsync, () => !_refreshing);
        CheckUpdatesCommand = new RelayCommand(CheckUpdatesAsync, () => !_checkingUpdates);

        L.LanguageChanged += OnLanguageChanged;
        ThemeManager.SystemThemeChanged += OnSystemThemeChanged;
        _timer.Tick += async (_, _) => await RefreshAsync();
    }

    public ObservableCollection<StationViewModel> Stations { get; } = new();
    public IReadOnlyList<MenuOption> LanguageOptions { get; }
    public IReadOnlyList<MenuOption> ThemeOptions { get; }

    public ICommand AddCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand CheckUpdatesCommand { get; }

    public bool IsEmpty => Stations.Count == 0;

    /// <summary>Time of the last check and the number of running stations.</summary>
    public string Status => _status();

    /// <summary>Result of the last action, stays until the next one.</summary>
    public string LastAction => _action();

    public bool ConfirmWake
    {
        get => _config.ConfirmWake;
        set { _config.ConfirmWake = value; SaveConfig(); OnPropertyChanged(); }
    }

    public bool ConfirmShutdown
    {
        get => _config.ConfirmShutdown;
        set { _config.ConfirmShutdown = value; SaveConfig(); OnPropertyChanged(); }
    }

    /// <summary>First check and the periodic ones.</summary>
    public void Start()
    {
        _timer.Start();
        _ = RefreshAsync();
    }

    public void Dispose()
    {
        _timer.Stop();
        _closing.Cancel();
        L.LanguageChanged -= OnLanguageChanged;
        ThemeManager.SystemThemeChanged -= OnSystemThemeChanged;
    }

    // ---------------------------------------------------------------- settings

    private void SetLanguage(string? code)
    {
        _config.Language = code;
        L.Current = L.Resolve(code);
        MarkSelectedOptions();
        SaveConfig();
    }

    private void SetTheme(string? code)
    {
        _config.Theme = code;
        ThemeManager.SetPreference(code);
        MarkSelectedOptions();
        SaveConfig();
    }

    private void MarkSelectedOptions()
    {
        var language = L.IsSupported(_config.Language) ? _config.Language : null;
        foreach (var o in LanguageOptions)
            o.IsSelected = !o.IsSeparator && o.Code == language;
        var theme = ThemeManager.IsSupported(_config.Theme) ? _config.Theme : null;
        foreach (var o in ThemeOptions)
            o.IsSelected = !o.IsSeparator && o.Code == theme;
    }

    private void OnSystemThemeChanged() => ThemeOptions[0].UpdateText();

    private void OnLanguageChanged()
    {
        foreach (var o in LanguageOptions.Concat(ThemeOptions))
            o.UpdateText();
        foreach (var s in Stations)
            s.UpdateAll();
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(LastAction));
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
            _dialogs.Error(L.ConfigSaveFailed(ConfigStore.FilePath, ex.Message));
            return false;
        }
    }

    // ---------------------------------------------------------------- status

    /// <summary>Probes all stations in parallel; all I/O is async so the window never freezes.</summary>
    public async Task RefreshAsync()
    {
        if (_refreshing || _closing.IsCancellationRequested)
            return;
        _refreshing = true;
        var previous = _status;
        SetStatus(() => L.StatusChecking);
        try
        {
            var results = await Task.WhenAll(Stations.ToList().Select(async s =>
                (Card: s, Probe: await StatusProbe.ProbeAsync(s.Station, _closing.Token))));
            var time = DateTime.Now;
            foreach (var (card, probe) in results)
                card.ApplyProbe(probe, time);
            var running = results.Count(r => r.Probe.State == NasState.Running);
            var total = results.Length;
            previous = total == 0 ? () => "" : () => L.StatusLastCheck(time, running, total);
        }
        catch (OperationCanceledException)
        {
            // window is closing
        }
        finally
        {
            _refreshing = false;
            SetStatus(previous);
            CommandManager.InvalidateRequerySuggested();
        }
    }

    private void SetStatus(Func<string> status)
    {
        _status = status;
        OnPropertyChanged(nameof(Status));
    }

    /// <summary>Shows the result of an action, prefixed with the time, until the next action.</summary>
    private void SetAction(Func<string> message)
    {
        var time = DateTime.Now;
        _action = () => $"{time:HH:mm}  {message()}";
        OnPropertyChanged(nameof(LastAction));
    }

    // ---------------------------------------------------------------- add / edit / remove

    private StationViewModel CreateCard(NasStation station) => new(station, PowerAsync, Edit, Remove);

    private void Add()
    {
        if (_dialogs.EditStation(null) is not { } station)
            return;
        _config.Stations.Add(station);
        if (!SaveConfig())
        {
            _config.Stations.Remove(station);
            return;
        }
        Stations.Add(CreateCard(station));
        OnPropertyChanged(nameof(IsEmpty));
        _ = RefreshAsync();
    }

    private void Edit(StationViewModel card)
    {
        if (_dialogs.EditStation(card.Station) is not { } edited)
            return;
        var index = _config.Stations.IndexOf(card.Station);
        _config.Stations[index] = edited;
        if (!SaveConfig())
        {
            _config.Stations[index] = card.Station;
            return;
        }
        Stations[Stations.IndexOf(card)] = CreateCard(edited);
        _ = RefreshAsync();
    }

    private void Remove(StationViewModel card)
    {
        if (!_dialogs.Confirm(L.RemoveCaption, L.ConfirmRemove(card.Name), L.Remove))
            return;
        var index = _config.Stations.IndexOf(card.Station);
        _config.Stations.RemoveAt(index);
        if (!SaveConfig())
        {
            _config.Stations.Insert(index, card.Station);
            return;
        }
        Stations.Remove(card);
        OnPropertyChanged(nameof(IsEmpty));
        _ = RefreshAsync();
    }

    // ---------------------------------------------------------------- wake / shutdown

    private Task PowerAsync(StationViewModel card) => card switch
    {
        { CanPower: false } => Task.CompletedTask,
        { State: NasState.Running } => ShutdownAsync(card),
        _ => WakeAsync(card),
    };

    private async Task WakeAsync(StationViewModel card)
    {
        var s = card.Station;
        if (!WakeOnLan.TryParseMac(s.Mac, out var mac))
        {
            _dialogs.Warn(L.NoMac(s.Name));
            return;
        }
        if (!IPAddress.TryParse(s.BroadcastAddress, out var broadcast))
            broadcast = IPAddress.Broadcast;
        if (_config.ConfirmWake &&
            !_dialogs.Confirm(L.WakeCaption, L.ConfirmWake(s.Name, broadcast.ToString(), WakeOnLan.Port, s.Mac), L.Wake))
            return;

        card.BeginAction(StationActivity.Waking);
        try
        {
            await WakeOnLan.SendAsync(mac, broadcast);
            card.ActionSent(DateTime.Now);
            SetAction(() => L.WakeSent(s.Name));
        }
        catch (Exception ex)
        {
            card.ActionFailed();
            _dialogs.Error(L.WakeFailed(ex.Message));
        }
    }

    private async Task ShutdownAsync(StationViewModel card)
    {
        var s = card.Station;
        if (s.UserName.Length == 0)
        {
            _dialogs.Warn(L.NoUser(s.Name));
            return;
        }
        if (_config.ConfirmShutdown &&
            !_dialogs.Confirm(L.ShutdownCaption, L.ConfirmShutdown(s.Name, s.Host), L.Shutdown))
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
                _dialogs.Error(L.PasswordUndecryptable);
                return;
            }
        }
        else
        {
            password = _dialogs.Ask(L.PasswordTitle, L.PasswordPrompt(s.UserName, s.Name), secret: true);
            if (password is null)
                return;
        }

        card.BeginAction(StationActivity.ShuttingDown);
        var sent = false;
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
                var otp = _dialogs.Ask(L.OtpTitle, L.OtpPrompt(s.UserName), secret: false);
                if (otp is null)
                    return;
                sid = await dsm.LoginAsync(s.UserName, password, otp.Trim(), _closing.Token);
            }

            // Success is only reported in the status line; errors below open a dialog.
            var confirmed = await dsm.ShutdownAsync(sid, _closing.Token);
            sent = true;
            card.ActionSent(DateTime.Now);
            SetAction(() => confirmed ? L.ShutdownConfirmed(s.Name) : L.ShutdownUnconfirmed(s.Name));
        }
        catch (OperationCanceledException) when (_closing.IsCancellationRequested)
        {
            // window is closing
        }
        catch (Exception ex)
        {
            card.ActionFailed();
            _dialogs.Error(L.ShutdownFailed(s.Name, Describe(ex, dsm.BaseUri)));
        }
        finally
        {
            if (!sent)
                card.ActionFailed();
        }
        await RefreshAsync();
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
    private async Task CheckUpdatesAsync()
    {
        _checkingUpdates = true;
        try
        {
            var current = UpdateChecker.CurrentVersion;
            var latest = await UpdateChecker.GetLatestVersionAsync(_closing.Token);
            if (latest <= current)
                _dialogs.Inform(L.UpdateCaption, L.UpdateNone(current.ToString()));
            else if (_dialogs.OfferUpdate(L.UpdateAvailable(latest.ToString()), L.UpdateAvailableText(current.ToString())))
                Process.Start(new ProcessStartInfo(UpdateChecker.ReleasePage) { UseShellExecute = true })?.Dispose();
        }
        catch (OperationCanceledException) when (_closing.IsCancellationRequested)
        {
            // window is closing
        }
        catch (Exception ex)
        {
            _dialogs.Warn(L.UpdateFailed(ex switch
            {
                OperationCanceledException => L.UpdateTimeout,
                FormatException => L.UpdateBadAnswer,
                _ => ex.Message,
            }));
        }
        finally
        {
            _checkingUpdates = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
