using System.Globalization;

namespace NasControl.Localization;

public enum Language
{
    Czech,
    English,
}

/// <summary>
/// All user-facing texts, Czech and English side by side.
/// Every property reads <see cref="Current"/> on access, so switching the language
/// only requires re-reading the texts (see MainForm.ApplyTexts).
/// </summary>
public static class L
{
    public static Language Current { get; set; } = Language.Czech;

    private static string T(string cs, string en) => Current == Language.English ? en : cs;

    /// <summary>"cs" / "en"; anything else (null) follows the Windows UI language.</summary>
    public static Language FromCode(string? code) => code switch
    {
        "cs" => Language.Czech,
        "en" => Language.English,
        _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "cs" or "sk" ? Language.Czech : Language.English,
    };

    public static string ToCode(Language language) => language == Language.English ? "en" : "cs";

    /// <summary>Language names are always shown in their own language.</summary>
    public static string NativeName(Language language) => language == Language.English ? "English" : "Čeština";

    // ------------------------------------------------------------ main window

    public static string AppTitle => T("NAS Control – ovládání Synology NAS", "NAS Control – Synology NAS power control");

    public static string Add => T("Přidat", "Add");
    public static string AddMenu => T("&Přidat…", "&Add…");
    public static string AddTip => T("Přidat novou stanici (Ins)", "Add a new station (Ins)");
    public static string Edit => T("Upravit", "Edit");
    public static string EditMenu => T("&Upravit…", "&Edit…");
    public static string EditTip => T("Upravit vybranou stanici (Enter)", "Edit the selected station (Enter)");
    public static string Remove => T("Odebrat", "Remove");
    public static string RemoveMenu => T("&Odebrat", "&Remove");
    public static string RemoveTip => T("Odebrat vybranou stanici (Del)", "Remove the selected station (Del)");
    public static string Wake => T("Zapnout", "Power on");
    public static string WakeMenu => T("&Zapnout", "Power &on");
    public static string WakeTip => T("Probudit stanici přes Wake-on-LAN", "Wake the station with Wake-on-LAN");
    public static string Shutdown => T("Vypnout", "Shut down");
    public static string ShutdownMenu => T("&Vypnout", "&Shut down");
    public static string ShutdownTip => T("Vypnout stanici přes DSM", "Shut the station down through DSM");
    public static string Refresh => T("Obnovit", "Refresh");
    public static string RefreshMenu => T("O&bnovit stav", "Re&fresh state");
    public static string RefreshTip => T("Zjistit stav všech stanic (F5)", "Check the state of all stations (F5)");

    public static string MenuStations => T("&Stanice", "&Stations");
    public static string MenuExit => T("&Konec", "E&xit");
    public static string MenuSettings => T("&Nastavení", "S&ettings");
    public static string MenuLanguage => T("&Jazyk", "&Language");
    public static string MenuConfirmWake => T("Potvrzovat &zapnutí", "Confirm power &on");
    public static string MenuConfirmShutdown => T("Potvrzovat &vypnutí", "Confirm &shutdown");

    public static string ColState => T("Stav", "State");
    public static string ColName => T("Název", "Name");
    public static string ColAddress => T("Adresa DSM", "DSM address");
    public static string ColMac => T("MAC adresa", "MAC address");
    public static string ColUser => T("Uživatel", "User");

    public static string StateRunning => T("Běží", "Running");
    public static string StateTransitional => T("Startuje / vypíná se", "Starting / shutting down");
    public static string StateOff => T("Vypnutá", "Off");
    public static string StateUnknown => T("Zjišťuji…", "Checking…");
    public static string NameNotResolved => T("název nelze přeložit", "name not resolved");
    public static string BusyWaking => T("Probouzím…", "Waking…");
    public static string BusyShuttingDown => T("Vypínám…", "Shutting down…");

    public static string StatusChecking => T("Zjišťuji stav stanic…", "Checking stations…");

    public static string StatusLastCheck(DateTime time, int running, int total, int intervalSeconds) => T(
        $"Poslední kontrola: {time:HH:mm:ss}   ·   běží {running} z {total}   ·   obnovuje se každých {intervalSeconds} s",
        $"Last check: {time:HH:mm:ss}   ·   {running} of {total} running   ·   refreshed every {intervalSeconds} s");

    public static string ConfigBroken(string backup) => T(
        $"Konfigurační soubor byl poškozený a nešel načíst.\nByl přejmenován na:\n{backup}",
        $"The configuration file was damaged and could not be loaded.\nIt was renamed to:\n{backup}");

    public static string ConfigLoadFailed(string message) => T(
        $"Konfiguraci se nepodařilo načíst:\n{message}",
        $"The configuration could not be loaded:\n{message}");

    public static string ConfigSaveFailed(string path, string message) => T(
        $"Konfiguraci se nepodařilo uložit do\n{path}\n\n{message}",
        $"The configuration could not be saved to\n{path}\n\n{message}");

    public static string RemoveCaption => T("Odebrat stanici", "Remove station");

    public static string ConfirmRemove(string name) => T(
        $"Odebrat stanici „{name}“ ze seznamu?\n\nNAS samotný zůstane beze změny.",
        $"Remove station \"{name}\" from the list?\n\nThe NAS itself is not changed.");

    // ------------------------------------------------------------ wake

    public static string WakeCaption => T("Zapnout NAS", "Power on NAS");

    public static string NoMac(string name) => T(
        $"Stanice „{name}“ nemá vyplněnou MAC adresu.\nDoplňte ji v úpravě stanice.",
        $"Station \"{name}\" has no MAC address.\nAdd it in the station settings.");

    public static string ConfirmWake(string name, string broadcast, int port, string mac, bool alreadyRunning) => T(
        $"Zapnout stanici „{name}“?\n\nNa adresu {broadcast} (UDP port {port}) se odešle paket Wake-on-LAN pro MAC {mac}."
            + (alreadyRunning ? "\n\nPozor: stanice podle posledního zjištění už běží." : ""),
        $"Power on station \"{name}\"?\n\nA Wake-on-LAN packet for MAC {mac} will be sent to {broadcast} (UDP port {port})."
            + (alreadyRunning ? "\n\nNote: according to the last check the station is already running." : ""));

    public static string WakeSent(string name) => T(
        $"Paket Wake-on-LAN odeslán na {name}. Start NAS trvá obvykle 1–3 minuty.",
        $"Wake-on-LAN packet sent to {name}. A NAS usually takes 1–3 minutes to start.");

    public static string WakeFailed(string message) => T(
        $"Paket Wake-on-LAN se nepodařilo odeslat:\n{message}",
        $"The Wake-on-LAN packet could not be sent:\n{message}");

    // ------------------------------------------------------------ shutdown

    public static string ShutdownCaption => T("Vypnout NAS", "Shut down NAS");

    public static string NoUser(string name) => T(
        $"Stanice „{name}“ nemá vyplněného uživatele.\nDoplňte účet DSM (člen skupiny administrators) v úpravě stanice.",
        $"Station \"{name}\" has no user.\nAdd a DSM account (member of the administrators group) in the station settings.");

    public static string ConfirmShutdown(string name, string host) => T(
        $"Opravdu vypnout stanici „{name}“ ({host})?\n\nVšechny služby NAS se ukončí a připojení k němu se přeruší.",
        $"Really shut down station \"{name}\" ({host})?\n\nAll NAS services will stop and connections to it will be dropped.");

    public static string PasswordUndecryptable => T(
        "Uložené heslo nejde dešifrovat (konfigurace byla nejspíš vytvořena jiným uživatelem Windows nebo na jiném počítači).\n\nZadejte heslo znovu v úpravě stanice.",
        "The stored password cannot be decrypted (the configuration was probably created by another Windows user or on another PC).\n\nEnter the password again in the station settings.");

    public static string PasswordTitle => T("Heslo k DSM", "DSM password");

    public static string PasswordPrompt(string user, string name) => T(
        $"Heslo účtu „{user}“ na stanici „{name}“:",
        $"Password of account \"{user}\" on station \"{name}\":");

    public static string OtpTitle => T("Dvoufázové ověření", "2-step verification");

    public static string OtpPrompt(string user) => T(
        $"Účet „{user}“ má zapnuté dvoufázové ověření.\nZadejte šestimístný kód z ověřovací aplikace:",
        $"Account \"{user}\" has 2-step verification enabled.\nEnter the 6-digit code from your authenticator app:");

    public static string ShutdownStatus(string name) => T($"Stanice {name} se vypíná.", $"Station {name} is shutting down.");

    public static string ShutdownConfirmed(string name) => T(
        $"Stanice „{name}“ potvrdila vypnutí. Vypínání trvá obvykle 1–2 minuty.",
        $"Station \"{name}\" confirmed the shutdown. It usually takes 1–2 minutes.");

    public static string ShutdownUnconfirmed(string name) => T(
        $"Příkaz k vypnutí byl odeslán, stanice „{name}“ ale neodpověděla.\nVypínání nejspíš už probíhá – sledujte stav v seznamu.",
        $"The shutdown command was sent but station \"{name}\" did not answer.\nIt is most likely shutting down already – watch the state in the list.");

    public static string ShutdownFailed(string name, string detail) => T(
        $"Stanici „{name}“ se nepodařilo vypnout.\n\n{detail}",
        $"Station \"{name}\" could not be shut down.\n\n{detail}");

    public static string HttpStatus(string server, int code) => T(
        $"Server {server} vrátil HTTP {code}. Zkontrolujte port a HTTPS.",
        $"Server {server} returned HTTP {code}. Check the port and HTTPS setting.");

    public static string CannotConnect(string server, string detail) => T(
        $"Nelze se připojit k DSM na {server}.\n({detail})",
        $"Cannot connect to DSM at {server}.\n({detail})");

    public static string Timeout(string server) => T(
        $"DSM na {server} neodpověděl včas.",
        $"DSM at {server} did not answer in time.");

    // ------------------------------------------------------------ common

    public static string ErrorCaption => T("Chyba", "Error");
    public static string WarningCaption => T("Upozornění", "Warning");
    public static string UnexpectedError => T("Neočekávaná chyba", "Unexpected error");
    public static string Ok => "OK";
    public static string Cancel => T("Zrušit", "Cancel");
    public static string Save => T("Uložit", "Save");

    // ------------------------------------------------------------ station dialog

    public static string EditAddTitle => T("Přidat stanici", "Add station");
    public static string EditEditTitle(string name) => T($"Upravit stanici – {name}", $"Edit station – {name}");
    public static string FieldName => T("Název:", "Name:");
    public static string FieldHost => T("IP adresa / hostname:", "IP address / hostname:");
    public static string FieldPort => T("Port DSM:", "DSM port:");
    public static string UseHttps => T("Použít HTTPS", "Use HTTPS");
    public static string FieldMac => T("MAC adresa:", "MAC address:");
    public static string MacPlaceholder => T("např. 00:11:32:AB:CD:EF", "e.g. 00:11:32:AB:CD:EF");
    public static string FieldBroadcast => T("Broadcast adresa:", "Broadcast address:");

    public static string BroadcastHint => T(
        "Pro Wake-on-LAN. Nejspolehlivější je adresa sítě NAS, např. 192.168.1.255.",
        "For Wake-on-LAN. The NAS subnet broadcast (e.g. 192.168.1.255) is the most reliable.");

    public static string FieldUser => T("Uživatel:", "User:");
    public static string FieldPassword => T("Heslo:", "Password:");
    public static string PasswordStoredPlaceholder => T("(uloženo – ponechte prázdné)", "(stored – leave empty)");
    public static string ClearPassword => T("Smazat uložené heslo", "Delete stored password");

    public static string PasswordHint => T(
        "Heslo se ukládá šifrovaně (Windows DPAPI). Bez uloženého hesla se aplikace zeptá při vypínání.",
        "The password is stored encrypted (Windows DPAPI). Without a stored password the app asks at shutdown.");

    public static string InvalidCaption => T("Neplatný údaj", "Invalid value");
    public static string ErrName => T("Vyplňte název stanice.", "Enter the station name.");

    public static string ErrHost => T(
        "Vyplňte platnou IP adresu nebo hostname (bez http:// a bez portu).",
        "Enter a valid IP address or hostname (without http:// and without the port).");

    public static string ErrMac => T(
        "MAC adresa musí mít 12 šestnáctkových číslic, např. 00:11:32:AB:CD:EF.",
        "The MAC address must have 12 hex digits, e.g. 00:11:32:AB:CD:EF.");

    public static string ErrBroadcast => T(
        "Broadcast adresa musí být IPv4 adresa, např. 192.168.1.255.",
        "The broadcast address must be an IPv4 address, e.g. 192.168.1.255.");

    // ------------------------------------------------------------ DSM errors

    public static string DsmNoSid => T(
        "DSM potvrdil přihlášení, ale nevrátil ID relace.",
        "DSM accepted the login but returned no session id.");

    public static string DsmNotDsm => T(
        "Server neodpověděl jako DSM Web API (zkontrolujte adresu, port a HTTPS).",
        "The server did not answer like the DSM Web API (check address, port and HTTPS).");

    public static string DsmLoginError(int? code) => code switch
    {
        400 => T("Nesprávné uživatelské jméno nebo heslo.", "Wrong user name or password."),
        401 => T("Účet je zakázaný.", "The account is disabled."),
        402 => T("Účet nemá oprávnění k přihlášení.", "The account is not permitted to log in."),
        403 => T("Účet má zapnuté dvoufázové ověření – je potřeba ověřovací kód.", "The account has 2-step verification enabled – a verification code is required."),
        404 => T("Ověřovací kód dvoufázového ověření nebyl přijat (neplatný nebo prošlý kód).", "The 2-step verification code was rejected (invalid or expired)."),
        406 => T("Účet musí mít nastavené dvoufázové ověření. Nastavte ho v DSM.", "The account must have 2-step verification set up. Set it up in DSM."),
        407 => T("IP adresa tohoto počítače je na NAS zablokovaná (automatické blokování po neúspěšných přihlášeních).", "This PC's IP address is blocked on the NAS (auto block after failed logins)."),
        408 or 409 or 410 => T("Platnost hesla vypršela nebo je nutné heslo změnit. Přihlaste se do DSM v prohlížeči a heslo změňte.", "The password expired or must be changed. Log in to DSM in a browser and change it."),
        _ => DsmCommonError(code),
    };

    public static string DsmShutdownError(int? code) => code switch
    {
        105 => T("Účet nemá oprávnění vypnout NAS. Vypnout může jen člen skupiny administrators.", "The account may not shut down the NAS. Only members of the administrators group can."),
        _ => DsmCommonError(code),
    };

    public static string DsmCommonError(int? code) => code switch
    {
        null => T("DSM vrátil chybu bez kódu.", "DSM returned an error without a code."),
        100 => T("Neznámá chyba DSM (kód 100).", "Unknown DSM error (code 100)."),
        101 => T("DSM odmítl požadavek: neplatný parametr (kód 101).", "DSM rejected the request: invalid parameter (code 101)."),
        102 => T("Požadované API na tomto NAS neexistuje (kód 102).", "The requested API does not exist on this NAS (code 102)."),
        103 => T("Požadovaná metoda API neexistuje (kód 103).", "The requested API method does not exist (code 103)."),
        104 => T("Tato verze API není na NAS podporovaná (kód 104).", "This API version is not supported by the NAS (code 104)."),
        105 => T("Účet nemá oprávnění k této operaci (kód 105).", "The account lacks permission for this operation (code 105)."),
        106 => T("Relace vypršela (kód 106). Zkuste to znovu.", "The session timed out (code 106). Try again."),
        107 => T("Relace byla přerušena jiným přihlášením (kód 107).", "The session was interrupted by another login (code 107)."),
        119 => T("Neplatné ID relace (kód 119). Zkuste to znovu.", "Invalid session id (code 119). Try again."),
        _ => T($"DSM vrátil chybu s kódem {code}.", $"DSM returned error code {code}."),
    };
}
