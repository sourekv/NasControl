using System.Globalization;

namespace NasControl.Localization;

public enum Language
{
    Czech,
    English,
    Slovak,
}

/// <summary>
/// All user-facing texts. Each language has its own text; arguments of <see cref="T"/> are
/// always in the order Czech, English, Slovak.
/// Every property reads <see cref="Current"/> on access, so switching the language
/// only requires re-reading the texts (see MainForm.ApplyTexts).
/// </summary>
public static class L
{
    public static Language Current { get; set; } = Language.Czech;

    private static string T(string cs, string en, string sk) => Current switch
    {
        Language.English => en,
        Language.Slovak => sk,
        _ => cs,
    };

    /// <summary>"cs" / "en" / "sk"; anything else (null) follows the Windows UI language, English if unsupported.</summary>
    public static Language FromCode(string? code) => code switch
    {
        "cs" => Language.Czech,
        "en" => Language.English,
        "sk" => Language.Slovak,
        _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
        {
            "cs" => Language.Czech,
            "sk" => Language.Slovak,
            _ => Language.English,
        },
    };

    public static string ToCode(Language language) => language switch
    {
        Language.English => "en",
        Language.Slovak => "sk",
        _ => "cs",
    };

    /// <summary>Language names are always shown in their own language.</summary>
    public static string NativeName(Language language) => language switch
    {
        Language.English => "English",
        Language.Slovak => "Slovenčina",
        _ => "Čeština",
    };

    // ------------------------------------------------------------ main window

    public static string AppTitle => T("NAS Control – ovládání Synology NAS", "NAS Control – Synology NAS power control", "NAS Control – ovládanie Synology NAS");

    public static string Add => T("Přidat", "Add", "Pridať");
    public static string AddMenu => T("&Přidat…", "&Add…", "&Pridať…");
    public static string AddTip => T("Přidat novou stanici (Ins)", "Add a new station (Ins)", "Pridať novú stanicu (Ins)");
    public static string Edit => T("Upravit", "Edit", "Upraviť");
    public static string EditMenu => T("&Upravit…", "&Edit…", "&Upraviť…");
    public static string EditTip => T("Upravit vybranou stanici (Enter)", "Edit the selected station (Enter)", "Upraviť vybranú stanicu (Enter)");
    public static string Remove => T("Odebrat", "Remove", "Odobrať");
    public static string RemoveMenu => T("&Odebrat", "&Remove", "&Odobrať");
    public static string RemoveTip => T("Odebrat vybranou stanici (Del)", "Remove the selected station (Del)", "Odobrať vybranú stanicu (Del)");
    public static string Wake => T("Zapnout", "Power on", "Zapnúť");
    public static string WakeMenu => T("&Zapnout", "Power &on", "&Zapnúť");
    public static string WakeTip => T("Probudit stanici přes Wake-on-LAN", "Wake the station with Wake-on-LAN", "Prebudiť stanicu cez Wake-on-LAN");
    public static string Shutdown => T("Vypnout", "Shut down", "Vypnúť");
    public static string ShutdownMenu => T("&Vypnout", "&Shut down", "&Vypnúť");
    public static string ShutdownTip => T("Vypnout stanici přes DSM", "Shut the station down through DSM", "Vypnúť stanicu cez DSM");
    public static string Refresh => T("Obnovit", "Refresh", "Obnoviť");
    public static string RefreshMenu => T("O&bnovit stav", "Re&fresh state", "O&bnoviť stav");
    public static string RefreshTip => T("Zjistit stav všech stanic (F5)", "Check the state of all stations (F5)", "Zistiť stav všetkých staníc (F5)");

    public static string MenuStations => T("&Stanice", "&Stations", "&Stanice");
    public static string MenuExit => T("&Konec", "E&xit", "&Koniec");
    public static string MenuSettings => T("&Nastavení", "S&ettings", "&Nastavenia");
    public static string MenuLanguage => T("&Jazyk", "&Language", "&Jazyk");
    public static string MenuColumns => T("Zobrazené &sloupce", "Visible &columns", "Zobrazené &stĺpce");
    public static string MenuConfirmWake => T("Potvrzovat &zapnutí", "Confirm power &on", "Potvrdzovať &zapnutie");
    public static string MenuConfirmShutdown => T("Potvrzovat &vypnutí", "Confirm &shutdown", "Potvrdzovať &vypnutie");

    public static string ColState => T("Stav", "State", "Stav");
    public static string ColName => T("Název", "Name", "Názov");
    public static string ColAddress => T("Adresa DSM", "DSM address", "Adresa DSM");
    public static string ColMac => T("MAC adresa", "MAC address", "MAC adresa");
    public static string ColUser => T("Uživatel", "User", "Používateľ");

    public static string StateRunning => T("Běží", "Running", "Beží");
    public static string StateTransitional => T("Startuje / vypíná se", "Starting / shutting down", "Štartuje / vypína sa");
    public static string StateOff => T("Vypnutá", "Off", "Vypnutá");
    public static string StateUnknown => T("Zjišťuji…", "Checking…", "Zisťujem…");
    public static string NameNotResolved => T("název nelze přeložit", "name not resolved", "názov sa nedá preložiť");
    public static string BusyWaking => T("Probouzím…", "Waking…", "Prebúdzam…");
    public static string BusyShuttingDown => T("Vypínám…", "Shutting down…", "Vypínam…");

    public static string StatusChecking => T("Zjišťuji stav stanic…", "Checking stations…", "Zisťujem stav staníc…");

    public static string StatusLastCheck(DateTime time, int running, int total, int intervalSeconds) => T(
        $"Poslední kontrola: {time:HH:mm:ss}   ·   běží {running} z {total}   ·   obnovuje se každých {intervalSeconds} s",
        $"Last check: {time:HH:mm:ss}   ·   {running} of {total} running   ·   refreshed every {intervalSeconds} s",
        $"Posledná kontrola: {time:HH:mm:ss}   ·   beží {running} z {total}   ·   obnovuje sa každých {intervalSeconds} s");

    public static string ConfigBroken(string backup) => T(
        $"Konfigurační soubor byl poškozený a nešel načíst.\nByl přejmenován na:\n{backup}",
        $"The configuration file was damaged and could not be loaded.\nIt was renamed to:\n{backup}",
        $"Konfiguračný súbor bol poškodený a nedal sa načítať.\nBol premenovaný na:\n{backup}");

    public static string ConfigLoadFailed(string message) => T(
        $"Konfiguraci se nepodařilo načíst:\n{message}",
        $"The configuration could not be loaded:\n{message}",
        $"Konfiguráciu sa nepodarilo načítať:\n{message}");

    public static string ConfigSaveFailed(string path, string message) => T(
        $"Konfiguraci se nepodařilo uložit do\n{path}\n\n{message}",
        $"The configuration could not be saved to\n{path}\n\n{message}",
        $"Konfiguráciu sa nepodarilo uložiť do\n{path}\n\n{message}");

    public static string RemoveCaption => T("Odebrat stanici", "Remove station", "Odobrať stanicu");

    public static string ConfirmRemove(string name) => T(
        $"Odebrat stanici „{name}“ ze seznamu?\n\nNAS samotný zůstane beze změny.",
        $"Remove station \"{name}\" from the list?\n\nThe NAS itself is not changed.",
        $"Odobrať stanicu „{name}“ zo zoznamu?\n\nSamotný NAS zostane bez zmeny.");

    // ------------------------------------------------------------ wake

    public static string WakeCaption => T("Zapnout NAS", "Power on NAS", "Zapnúť NAS");

    public static string NoMac(string name) => T(
        $"Stanice „{name}“ nemá vyplněnou MAC adresu.\nDoplňte ji v úpravě stanice.",
        $"Station \"{name}\" has no MAC address.\nAdd it in the station settings.",
        $"Stanica „{name}“ nemá vyplnenú MAC adresu.\nDoplňte ju v úprave stanice.");

    public static string ConfirmWake(string name, string broadcast, int port, string mac, bool alreadyRunning) => T(
        $"Zapnout stanici „{name}“?\n\nNa adresu {broadcast} (UDP port {port}) se odešle paket Wake-on-LAN pro MAC {mac}."
            + (alreadyRunning ? "\n\nPozor: stanice podle posledního zjištění už běží." : ""),
        $"Power on station \"{name}\"?\n\nA Wake-on-LAN packet for MAC {mac} will be sent to {broadcast} (UDP port {port})."
            + (alreadyRunning ? "\n\nNote: according to the last check the station is already running." : ""),
        $"Zapnúť stanicu „{name}“?\n\nNa adresu {broadcast} (UDP port {port}) sa odošle paket Wake-on-LAN pre MAC {mac}."
            + (alreadyRunning ? "\n\nPozor: stanica podľa poslednej kontroly už beží." : ""));

    public static string WakeSent(string name) => T(
        $"Paket Wake-on-LAN odeslán na {name}. Start NAS trvá obvykle 1–3 minuty.",
        $"Wake-on-LAN packet sent to {name}. A NAS usually takes 1–3 minutes to start.",
        $"Paket Wake-on-LAN odoslaný na {name}. Štart NAS trvá zvyčajne 1–3 minúty.");

    public static string WakeFailed(string message) => T(
        $"Paket Wake-on-LAN se nepodařilo odeslat:\n{message}",
        $"The Wake-on-LAN packet could not be sent:\n{message}",
        $"Paket Wake-on-LAN sa nepodarilo odoslať:\n{message}");

    // ------------------------------------------------------------ shutdown

    public static string ShutdownCaption => T("Vypnout NAS", "Shut down NAS", "Vypnúť NAS");

    public static string NoUser(string name) => T(
        $"Stanice „{name}“ nemá vyplněného uživatele.\nDoplňte účet DSM (člen skupiny administrators) v úpravě stanice.",
        $"Station \"{name}\" has no user.\nAdd a DSM account (member of the administrators group) in the station settings.",
        $"Stanica „{name}“ nemá vyplneného používateľa.\nDoplňte účet DSM (člen skupiny administrators) v úprave stanice.");

    public static string ConfirmShutdown(string name, string host) => T(
        $"Opravdu vypnout stanici „{name}“ ({host})?\n\nVšechny služby NAS se ukončí a připojení k němu se přeruší.",
        $"Really shut down station \"{name}\" ({host})?\n\nAll NAS services will stop and connections to it will be dropped.",
        $"Naozaj vypnúť stanicu „{name}“ ({host})?\n\nVšetky služby NAS sa ukončia a pripojenia k nemu sa prerušia.");

    public static string PasswordUndecryptable => T(
        "Uložené heslo nejde dešifrovat (konfigurace byla nejspíš vytvořena jiným uživatelem Windows nebo na jiném počítači).\n\nZadejte heslo znovu v úpravě stanice.",
        "The stored password cannot be decrypted (the configuration was probably created by another Windows user or on another PC).\n\nEnter the password again in the station settings.",
        "Uložené heslo sa nedá dešifrovať (konfiguráciu zrejme vytvoril iný používateľ Windows alebo bola vytvorená na inom počítači).\n\nZadajte heslo znova v úprave stanice.");

    public static string PasswordTitle => T("Heslo k DSM", "DSM password", "Heslo k DSM");

    public static string PasswordPrompt(string user, string name) => T(
        $"Heslo účtu „{user}“ na stanici „{name}“:",
        $"Password of account \"{user}\" on station \"{name}\":",
        $"Heslo účtu „{user}“ na stanici „{name}“:");

    public static string OtpTitle => T("Dvoufázové ověření", "2-step verification", "Dvojstupňové overenie");

    public static string OtpPrompt(string user) => T(
        $"Účet „{user}“ má zapnuté dvoufázové ověření.\nZadejte šestimístný kód z ověřovací aplikace:",
        $"Account \"{user}\" has 2-step verification enabled.\nEnter the 6-digit code from your authenticator app:",
        $"Účet „{user}“ má zapnuté dvojstupňové overenie.\nZadajte šesťmiestny kód z overovacej aplikácie:");

    public static string ShutdownStatus(string name) => T(
        $"Stanice {name} se vypíná.",
        $"Station {name} is shutting down.",
        $"Stanica {name} sa vypína.");

    public static string ShutdownConfirmed(string name) => T(
        $"Stanice „{name}“ potvrdila vypnutí. Vypínání trvá obvykle 1–2 minuty.",
        $"Station \"{name}\" confirmed the shutdown. It usually takes 1–2 minutes.",
        $"Stanica „{name}“ potvrdila vypnutie. Vypínanie trvá zvyčajne 1–2 minúty.");

    public static string ShutdownUnconfirmed(string name) => T(
        $"Příkaz k vypnutí byl odeslán, stanice „{name}“ ale neodpověděla.\nVypínání nejspíš už probíhá – sledujte stav v seznamu.",
        $"The shutdown command was sent but station \"{name}\" did not answer.\nIt is most likely shutting down already – watch the state in the list.",
        $"Príkaz na vypnutie bol odoslaný, stanica „{name}“ však neodpovedala.\nVypínanie už zrejme prebieha – sledujte stav v zozname.");

    public static string ShutdownFailed(string name, string detail) => T(
        $"Stanici „{name}“ se nepodařilo vypnout.\n\n{detail}",
        $"Station \"{name}\" could not be shut down.\n\n{detail}",
        $"Stanicu „{name}“ sa nepodarilo vypnúť.\n\n{detail}");

    public static string HttpStatus(string server, int code) => T(
        $"Server {server} vrátil HTTP {code}. Zkontrolujte port a HTTPS.",
        $"Server {server} returned HTTP {code}. Check the port and HTTPS setting.",
        $"Server {server} vrátil HTTP {code}. Skontrolujte port a HTTPS.");

    public static string CannotConnect(string server, string detail) => T(
        $"Nelze se připojit k DSM na {server}.\n({detail})",
        $"Cannot connect to DSM at {server}.\n({detail})",
        $"Nedá sa pripojiť k DSM na {server}.\n({detail})");

    public static string Timeout(string server) => T(
        $"DSM na {server} neodpověděl včas.",
        $"DSM at {server} did not answer in time.",
        $"DSM na {server} neodpovedal včas.");

    // ------------------------------------------------------------ common

    public static string ErrorCaption => T("Chyba", "Error", "Chyba");
    public static string WarningCaption => T("Upozornění", "Warning", "Upozornenie");
    public static string UnexpectedError => T("Neočekávaná chyba", "Unexpected error", "Neočakávaná chyba");
    public static string Ok => "OK";
    public static string Cancel => T("Zrušit", "Cancel", "Zrušiť");
    public static string Save => T("Uložit", "Save", "Uložiť");

    // ------------------------------------------------------------ station dialog

    public static string EditAddTitle => T("Přidat stanici", "Add station", "Pridať stanicu");
    public static string EditEditTitle(string name) => T($"Upravit stanici – {name}", $"Edit station – {name}", $"Upraviť stanicu – {name}");
    public static string FieldName => T("Název:", "Name:", "Názov:");
    public static string FieldHost => T("IP adresa / hostname:", "IP address / hostname:", "IP adresa / hostname:");
    public static string FieldPort => T("Port DSM:", "DSM port:", "Port DSM:");
    public static string UseHttps => T("Použít HTTPS", "Use HTTPS", "Použiť HTTPS");
    public static string FieldMac => T("MAC adresa:", "MAC address:", "MAC adresa:");
    public static string MacPlaceholder => T("např. 00:11:32:AB:CD:EF", "e.g. 00:11:32:AB:CD:EF", "napr. 00:11:32:AB:CD:EF");
    public static string FieldBroadcast => T("Broadcast adresa:", "Broadcast address:", "Broadcast adresa:");

    public static string BroadcastHint => T(
        "Pro Wake-on-LAN. Nejspolehlivější je adresa sítě NAS, např. 192.168.1.255.",
        "For Wake-on-LAN. The NAS subnet broadcast (e.g. 192.168.1.255) is the most reliable.",
        "Pre Wake-on-LAN. Najspoľahlivejšia je adresa siete NAS, napr. 192.168.1.255.");

    public static string FieldUser => T("Uživatel:", "User:", "Používateľ:");
    public static string FieldPassword => T("Heslo:", "Password:", "Heslo:");
    public static string PasswordStoredPlaceholder => T("(uloženo – ponechte prázdné)", "(stored – leave empty)", "(uložené – nechajte prázdne)");
    public static string ClearPassword => T("Smazat uložené heslo", "Delete stored password", "Vymazať uložené heslo");

    public static string PasswordHint => T(
        "Heslo se ukládá šifrovaně (Windows DPAPI). Bez uloženého hesla se aplikace zeptá při vypínání.",
        "The password is stored encrypted (Windows DPAPI). Without a stored password the app asks at shutdown.",
        "Heslo sa ukladá šifrovane (Windows DPAPI). Bez uloženého hesla sa aplikácia opýta pri vypínaní.");

    public static string InvalidCaption => T("Neplatný údaj", "Invalid value", "Neplatný údaj");
    public static string ErrName => T("Vyplňte název stanice.", "Enter the station name.", "Vyplňte názov stanice.");

    public static string ErrHost => T(
        "Vyplňte platnou IP adresu nebo hostname (bez http:// a bez portu).",
        "Enter a valid IP address or hostname (without http:// and without the port).",
        "Vyplňte platnú IP adresu alebo hostname (bez http:// a bez portu).");

    public static string ErrMac => T(
        "MAC adresa musí mít 12 šestnáctkových číslic, např. 00:11:32:AB:CD:EF.",
        "The MAC address must have 12 hex digits, e.g. 00:11:32:AB:CD:EF.",
        "MAC adresa musí mať 12 šestnástkových číslic, napr. 00:11:32:AB:CD:EF.");

    public static string ErrBroadcast => T(
        "Broadcast adresa musí být IPv4 adresa, např. 192.168.1.255.",
        "The broadcast address must be an IPv4 address, e.g. 192.168.1.255.",
        "Broadcast adresa musí byť IPv4 adresa, napr. 192.168.1.255.");

    // ------------------------------------------------------------ DSM errors

    public static string DsmNoSid => T(
        "DSM potvrdil přihlášení, ale nevrátil ID relace.",
        "DSM accepted the login but returned no session id.",
        "DSM potvrdil prihlásenie, ale nevrátil ID relácie.");

    public static string DsmNotDsm => T(
        "Server neodpověděl jako DSM Web API (zkontrolujte adresu, port a HTTPS).",
        "The server did not answer like the DSM Web API (check address, port and HTTPS).",
        "Server neodpovedal ako DSM Web API (skontrolujte adresu, port a HTTPS).");

    public static string DsmLoginError(int? code) => code switch
    {
        400 => T("Nesprávné uživatelské jméno nebo heslo.",
                 "Wrong user name or password.",
                 "Nesprávne používateľské meno alebo heslo."),
        401 => T("Účet je zakázaný.",
                 "The account is disabled.",
                 "Účet je zakázaný."),
        402 => T("Účet nemá oprávnění k přihlášení.",
                 "The account is not permitted to log in.",
                 "Účet nemá oprávnenie na prihlásenie."),
        403 => T("Účet má zapnuté dvoufázové ověření – je potřeba ověřovací kód.",
                 "The account has 2-step verification enabled – a verification code is required.",
                 "Účet má zapnuté dvojstupňové overenie – je potrebný overovací kód."),
        404 => T("Ověřovací kód dvoufázového ověření nebyl přijat (neplatný nebo prošlý kód).",
                 "The 2-step verification code was rejected (invalid or expired).",
                 "Overovací kód dvojstupňového overenia nebol prijatý (neplatný alebo exspirovaný kód)."),
        406 => T("Účet musí mít nastavené dvoufázové ověření. Nastavte ho v DSM.",
                 "The account must have 2-step verification set up. Set it up in DSM.",
                 "Účet musí mať nastavené dvojstupňové overenie. Nastavte ho v DSM."),
        407 => T("IP adresa tohoto počítače je na NAS zablokovaná (automatické blokování po neúspěšných přihlášeních).",
                 "This PC's IP address is blocked on the NAS (auto block after failed logins).",
                 "IP adresa tohto počítača je na NAS zablokovaná (automatické blokovanie po neúspešných prihláseniach)."),
        408 or 409 or 410 => T("Platnost hesla vypršela nebo je nutné heslo změnit. Přihlaste se do DSM v prohlížeči a heslo změňte.",
                 "The password expired or must be changed. Log in to DSM in a browser and change it.",
                 "Platnosť hesla vypršala alebo je potrebné heslo zmeniť. Prihláste sa do DSM v prehliadači a heslo zmeňte."),
        _ => DsmCommonError(code),
    };

    public static string DsmShutdownError(int? code) => code switch
    {
        105 => T("Účet nemá oprávnění vypnout NAS. Vypnout může jen člen skupiny administrators.",
                 "The account may not shut down the NAS. Only members of the administrators group can.",
                 "Účet nemá oprávnenie vypnúť NAS. Vypnúť ho môže iba člen skupiny administrators."),
        _ => DsmCommonError(code),
    };

    public static string DsmCommonError(int? code) => code switch
    {
        null => T("DSM vrátil chybu bez kódu.", "DSM returned an error without a code.", "DSM vrátil chybu bez kódu."),
        100 => T("Neznámá chyba DSM (kód 100).", "Unknown DSM error (code 100).", "Neznáma chyba DSM (kód 100)."),
        101 => T("DSM odmítl požadavek: neplatný parametr (kód 101).", "DSM rejected the request: invalid parameter (code 101).", "DSM odmietol požiadavku: neplatný parameter (kód 101)."),
        102 => T("Požadované API na tomto NAS neexistuje (kód 102).", "The requested API does not exist on this NAS (code 102).", "Požadované API na tomto NAS neexistuje (kód 102)."),
        103 => T("Požadovaná metoda API neexistuje (kód 103).", "The requested API method does not exist (code 103).", "Požadovaná metóda API neexistuje (kód 103)."),
        104 => T("Tato verze API není na NAS podporovaná (kód 104).", "This API version is not supported by the NAS (code 104).", "Táto verzia API nie je na NAS podporovaná (kód 104)."),
        105 => T("Účet nemá oprávnění k této operaci (kód 105).", "The account lacks permission for this operation (code 105).", "Účet nemá oprávnenie na túto operáciu (kód 105)."),
        106 => T("Relace vypršela (kód 106). Zkuste to znovu.", "The session timed out (code 106). Try again.", "Relácia vypršala (kód 106). Skúste to znova."),
        107 => T("Relace byla přerušena jiným přihlášením (kód 107).", "The session was interrupted by another login (code 107).", "Relácia bola prerušená iným prihlásením (kód 107)."),
        119 => T("Neplatné ID relace (kód 119). Zkuste to znovu.", "Invalid session id (code 119). Try again.", "Neplatné ID relácie (kód 119). Skúste to znova."),
        _ => T($"DSM vrátil chybu s kódem {code}.", $"DSM returned error code {code}.", $"DSM vrátil chybu s kódom {code}."),
    };
}
