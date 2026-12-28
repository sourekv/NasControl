using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Data;
using System.Windows.Markup;

namespace NasControl.Localization;

/// <summary>One entry of Languages/languages.json.</summary>
public sealed record LanguageInfo(string Code, string Name);

/// <summary>
/// User-facing texts. The list of languages is in Languages/languages.json, the texts of each
/// language in Languages/&lt;code&gt;.json (flat "key": "text" objects, placeholders as {name}).
/// The JSON files are embedded in the exe.
///
/// Each property/method below is one key; the key is the member name unless stated otherwise.
/// Texts are read on every access, so switching <see cref="Current"/> and re-reading the
/// texts switches the UI language (XAML does it by itself with <see cref="T"/>).
/// </summary>
public static class L
{
    private const string ResourcePrefix = "NasControl.Languages.";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private sealed record LanguageList(string Fallback, List<LanguageInfo> Languages);

    private static readonly LanguageList List = ReadResource<LanguageList>("languages.json");

    private static string _current = List.Fallback;
    private static IReadOnlyDictionary<string, string> _texts = LoadDictionary(List.Fallback);

    /// <summary>Supported languages in menu order.</summary>
    public static IReadOnlyList<LanguageInfo> Languages => List.Languages;

    /// <summary>Language used when the Windows UI language is not supported.</summary>
    public static string FallbackCode => List.Fallback;

    /// <summary>Code of the active language, e.g. "cs".</summary>
    public static string Current
    {
        get => _current;
        set
        {
            if (!IsSupported(value))
                throw new ArgumentException($"Unsupported language '{value}'.", nameof(value));
            _texts = LoadDictionary(value);
            _current = value;
            Loc.Instance.Refresh();
            LanguageChanged?.Invoke();
        }
    }

    /// <summary>Raised after <see cref="Current"/> was set.</summary>
    public static event Action? LanguageChanged;

    public static bool IsSupported(string? code) => List.Languages.Any(l => l.Code == code);

    /// <summary>The saved code if supported, otherwise the Windows UI language if supported, otherwise the fallback.</summary>
    public static string Resolve(string? savedCode)
    {
        if (IsSupported(savedCode))
            return savedCode!;
        var windows = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return IsSupported(windows) ? windows : List.Fallback;
    }

    /// <summary>Loads the dictionary of one language (public for tests).</summary>
    public static IReadOnlyDictionary<string, string> LoadDictionary(string code) =>
        ReadResource<Dictionary<string, string>>(code + ".json");

    private static T ReadResource<T>(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourcePrefix + name)
            ?? throw new InvalidOperationException($"Missing embedded resource {ResourcePrefix}{name}.");
        return JsonSerializer.Deserialize<T>(stream, JsonOptions)
            ?? throw new InvalidOperationException($"Empty resource {name}.");
    }

    /// <summary>Text for a key; a missing key shows as [key] so it is easy to spot.</summary>
    public static string Get(string key) => _texts.TryGetValue(key, out var text) ? text : $"[{key}]";

    private static string Text([CallerMemberName] string key = "") => Get(key);

    /// <summary>Text with {placeholder} values filled in.</summary>
    private static string Format(string key, params (string Name, object? Value)[] values)
    {
        var text = Get(key);
        foreach (var (name, value) in values)
            text = text.Replace("{" + name + "}", Convert.ToString(value, CultureInfo.CurrentCulture));
        return text;
    }

    // ------------------------------------------------------------ main window


    public static string AddTip => Text();
    public static string RefreshTip => Text();
    public static string SettingsTip => Text();
    public static string AddMenu => Text();
    public static string EditMenu => Text();
    public static string RemoveMenu => Text();
    public static string EditTip => Text();
    public static string RemoveTip => Text();
    public static string PowerWait => Text();
    public static string EmptyTitle => Text();
    public static string EmptyHint => Text();
    public static string EmptyAdd => Text();
    public static string MacHint => Text();
    public static string ErrPort => Text();

    public static string Remove => Text();
    public static string Wake => Text();
    public static string Shutdown => Text();

    public static string MenuUpdates => Text();
    public static string MenuLanguage => Text();
    public static string MenuTheme => Text();
    /// <summary>"Use Windows setting (current value)" – first item of the Language and Theme submenus.</summary>
    public static string FollowWindowsAs(string current) => Format(nameof(FollowWindowsAs), ("current", current));
    public static string ThemeLight => Text();
    public static string ThemeDark => Text();
    public static string MenuConfirmWake => Text();
    public static string MenuConfirmShutdown => Text();

    public static string StateRunning => Text();
    public static string StateTransitional => Text();
    public static string StateOff => Text();
    public static string StateUnknown => Text();
    public static string NameNotResolved => Text();
    public static string BusyWaking => Text();
    public static string BusyShuttingDown => Text();

    public static string StatusChecking => Text();

    public static string StatusLastCheck(DateTime time, int running, int total) =>
        Format(nameof(StatusLastCheck), ("time", time.ToString("HH:mm:ss")), ("running", running), ("total", total));

    public static string ConfigBroken(string backup) => Format(nameof(ConfigBroken), ("path", backup));
    public static string ConfigLoadFailed(string message) => Format(nameof(ConfigLoadFailed), ("message", message));
    public static string ConfigSaveFailed(string path, string message) => Format(nameof(ConfigSaveFailed), ("path", path), ("message", message));

    public static string RemoveCaption => Text();
    public static string ConfirmRemove(string name) => Format(nameof(ConfirmRemove), ("name", name));

    // ------------------------------------------------------------ updates

    public static string UpdateCaption => Text();
    public static string UpdateNone(string current) => Format(nameof(UpdateNone), ("current", current));
    public static string UpdateAvailable(string latest) => Format(nameof(UpdateAvailable), ("latest", latest));
    public static string UpdateAvailableText(string current) => Format(nameof(UpdateAvailableText), ("current", current));
    public static string UpdateOpenPage => Text();
    public static string UpdateLater => Text();
    public static string UpdateFailed(string reason) => Format(nameof(UpdateFailed), ("reason", reason));
    public static string UpdateTimeout => Text();
    public static string UpdateBadAnswer => Text();

    // ------------------------------------------------------------ wake

    public static string WakeCaption => Text();
    public static string NoMac(string name) => Format(nameof(NoMac), ("name", name));

    public static string ConfirmWake(string name, string broadcast, int port, string mac) =>
        Format(nameof(ConfirmWake), ("name", name), ("broadcast", broadcast), ("port", port), ("mac", mac));

    public static string WakeSent(string name) => Format(nameof(WakeSent), ("name", name));
    public static string WakeFailed(string message) => Format(nameof(WakeFailed), ("message", message));

    // ------------------------------------------------------------ shutdown

    public static string ShutdownCaption => Text();
    public static string NoUser(string name) => Format(nameof(NoUser), ("name", name));
    public static string ConfirmShutdown(string name, string host) => Format(nameof(ConfirmShutdown), ("name", name), ("host", host));
    public static string PasswordUndecryptable => Text();
    public static string PasswordTitle => Text();
    public static string PasswordPrompt(string user, string name) => Format(nameof(PasswordPrompt), ("user", user), ("name", name));
    public static string OtpTitle => Text();
    public static string OtpPrompt(string user) => Format(nameof(OtpPrompt), ("user", user));
    public static string ShutdownConfirmed(string name) => Format(nameof(ShutdownConfirmed), ("name", name));
    public static string ShutdownUnconfirmed(string name) => Format(nameof(ShutdownUnconfirmed), ("name", name));
    public static string ShutdownFailed(string name, string detail) => Format(nameof(ShutdownFailed), ("name", name), ("detail", detail));
    public static string HttpStatus(string server, int code) => Format(nameof(HttpStatus), ("server", server), ("code", code));
    public static string CannotConnect(string server, string detail) => Format(nameof(CannotConnect), ("server", server), ("detail", detail));
    public static string DsmRefused(string server) => Format(nameof(DsmRefused), ("server", server));
    public static string Timeout(string server) => Format(nameof(Timeout), ("server", server));

    // ------------------------------------------------------------ common

    public static string ErrorCaption => Text();
    public static string WarningCaption => Text();
    public static string UnexpectedError => Text();
    public static string Ok => Text();
    public static string Cancel => Text();
    public static string Save => Text();

    // ------------------------------------------------------------ station dialog

    public static string EditAddTitle => Text();
    public static string EditEditTitle(string name) => Format(nameof(EditEditTitle), ("name", name));
    public static string FieldName => Text();
    public static string FieldHost => Text();
    public static string FieldPort => Text();
    public static string UseHttps => Text();
    public static string FieldMac => Text();
    public static string FieldBroadcast => Text();
    public static string BroadcastHint => Text();
    public static string FieldUser => Text();
    public static string FieldPassword => Text();
    public static string ClearPassword => Text();
    public static string FieldPicture => Text();
    public static string PictureChoose => Text();
    public static string IconOneBay => Text();
    public static string IconTwoBays => Text();
    public static string IconFourBays => Text();
    public static string IconFiveBays => Text();
    public static string IconSixBays => Text();
    public static string IconEightBays => Text();
    public static string IconTwelveBays => Text();
    public static string PictureHint => Text();
    public static string PictureFiles => Text();
    public static string ErrPicture => Text();
    public static string ErrPictureSave(string message) => Format(nameof(ErrPictureSave), ("message", message));
    public static string ErrName => Text();
    public static string ErrHost => Text();
    public static string ErrMac => Text();
    public static string ErrBroadcast => Text();

    // ------------------------------------------------------------ DSM errors

    public static string DsmNoSid => Text();
    public static string DsmNotDsm => Text();

    /// <summary>Keys DsmLoginError.400 … .407 and DsmLoginError.PasswordExpired (408–410).</summary>
    public static string DsmLoginError(int? code) => code switch
    {
        400 or 401 or 402 or 403 or 404 or 406 or 407 => Get($"DsmLoginError.{code}"),
        408 or 409 or 410 => Get("DsmLoginError.PasswordExpired"),
        _ => DsmCommonError(code),
    };

    /// <summary>Key DsmShutdownError.105.</summary>
    public static string DsmShutdownError(int? code) => code switch
    {
        105 => Get("DsmShutdownError.105"),
        _ => DsmCommonError(code),
    };

    /// <summary>Keys DsmError.100 … .107, .119, DsmErrorNoCode and DsmErrorOther.</summary>
    public static string DsmCommonError(int? code) => code switch
    {
        null => Get("DsmErrorNoCode"),
        100 or 101 or 102 or 103 or 104 or 105 or 106 or 107 or 119 => Get($"DsmError.{code}"),
        _ => Format("DsmErrorOther", ("code", code)),
    };
}

/// <summary>Indexer source for XAML bindings: <c>{Binding [Key], Source={x:Static loc:Loc.Instance}}</c>.</summary>
public sealed class Loc : INotifyPropertyChanged
{
    public static Loc Instance { get; } = new();

    public string this[string key] => L.Get(key);

    public event PropertyChangedEventHandler? PropertyChanged;

    internal void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(Binding.IndexerName));
}

/// <summary>XAML shortcut for a live localized text: <c>Text="{loc:T Key}"</c>.</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class T : MarkupExtension
{
    public T() { }
    public T(string key) => Key = key;

    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding($"[{Key}]") { Source = Loc.Instance, Mode = BindingMode.OneWay }.ProvideValue(serviceProvider);
}
