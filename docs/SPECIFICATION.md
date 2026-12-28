# NAS Control – Application Specification

Version 2.3 · Windows 10/11 desktop application for powering NAS stations on and off.

## 1. Purpose and scope

NAS Control lets one Windows user manage several NAS stations from a single window:

- see at a glance whether each station is running, starting / shutting down, or off,
- power a station on with Wake-on-LAN,
- shut a station down cleanly through its own system.

Power on and state detection work with any device that supports Wake-on-LAN and has an open TCP port.
Shutdown is specific to the NAS system; the only one implemented is Synology DSM. The app was tested
only with Synology NAS stations.

Out of scope: anything else the NAS offers (file access, updates, monitoring beyond reachability),
remote access across the internet, multiple Windows users sharing one configuration.

## 2. Platform and distribution

| Item | Value |
|---|---|
| OS | Windows 10 or 11, x64 |
| Technology | .NET 10, WPF |
| Distribution | One self-contained `NasControl.exe` (~63 MB); no runtime installation required |
| Icon | Embedded application icon, so the exe can be pinned to the taskbar |
| DPI | Scales with the Windows display setting (WPF, system DPI aware) |
| Installation | None – copy the exe anywhere and run it |

## 3. User interface

### 3.1 Main window

The look (colours, cards, round power button, gear menu) is shared with TasmoPanel and WinDok.

From top to bottom:

1. **Header** – the app name and three icon buttons: Add station, Refresh, Settings (gear, section 3.2).
2. **Station cards** – one card per station, wrapped to the window width:
   - the NAS icon (1, 2, 4, 5, 6, 8 or 12 drives) or the picture chosen for the station, and the station name; the tooltip shows the IP address or hostname,
   - a coloured dot and the state (section 4),
   - the round **power button** with its action written below it,
   - small Edit and Remove icons in the corner; the same commands are in the card's right-click menu.

   The picture is in colour while the station is running, otherwise grey and dimmed. In the dark theme
   it lies on a light plate, so that a black NAS stays visible.

   MAC address, port and user are only in the station dialog. With no station the window shows
   a short hint and an *Add station* button.

3. **Status lines** – two parts:
   - the result of the last successful power on / shutdown, prefixed with the time (`HH:mm`);
     it stays until the next action and is hidden before the first one,
   - time of the last state check and how many stations are running, or "Checking stations…"
     while a check runs.

   Successful actions are reported only here, without a dialog. Errors and warnings always
   open a dialog that has to be confirmed.

**Window size** – the window opens in the size and position in which it was last closed, maximized if it
was maximized. If that place is no longer on a screen (a disconnected monitor), it moves to the nearest
one. With nothing saved it opens in the middle of the screen, sized for the stations: two to four cards
side by side, at most two rows. The values are in `window.json` next to `config.json`; a missing or damaged
file means the default size.

**The power button** does the one thing that makes sense in the current state:

| State | Button | Action |
|---|---|---|
| Running | amber, *Shut down* | Shutdown (section 6) |
| Off | grey, *Power on* | Wake-on-LAN (section 5) |
| Checking…, Starting / Shutting down, Waking…, Shutting down… | disabled, *Please wait* | – |

After a command was sent the card shows **Waking…** until the station is running, or
**Shutting down…** until it is off. If that does not happen within **3 minutes**, the card shows the
detected state again and the button can be used again.

Keyboard: **F5** refresh, **Ins** add; Tab moves between the buttons, Space presses them. In the
confirmation dialogs the focus is on *Cancel*. Edit and Remove are disabled while a command is
being sent to the station.

### 3.2 Settings menu

Opened by the gear button:

| Item | Behaviour | Default |
|---|---|---|
| Add station… | Same as the Add button | |
| Language → Use Windows setting / Čeština / English | Switches all texts immediately, no restart. The active choice is checked (section 3.4). | Use Windows setting |
| Theme → Use Windows setting / Light / Dark | Switches the colours immediately (section 3.5). | Use Windows setting |
| Confirm power on | Checked = ask before sending Wake-on-LAN | On |
| Confirm shutdown | Checked = ask before shutting a station down | On |
| Check for updates… | Section 3.6 | |

Both submenus start with *Use Windows setting (current value)*, e.g. *Use Windows setting
(Čeština)* or *Use Windows setting (dark)*, followed by a separator and the fixed choices.
The value in brackets is what the Windows setting currently resolves to.

All settings are saved to the configuration file immediately.

### 3.3 Station dialog (Add / Edit)

| Field | Rules |
|---|---|
| Name | Required |
| IP address / hostname | Required, no spaces, no `/` (no `http://`, no port) |
| Port | 1–65535. TCP port used for the state and for shutdown. Default 5001 (Synology DSM, HTTPS). |
| Use HTTPS | Default on. Toggling switches the port between 5000 and 5001 if it is at the other default. |
| MAC address | Optional (required only for Power on). 12 hex digits; separators `:` `-` `.` or none. Stored as `AA:BB:CC:DD:EE:FF`. |
| Broadcast address | IPv4. Empty means `255.255.255.255`. |
| User | Account used for shutdown |
| Icon / picture | Look of the card: the NAS icon with 1, 2 (default), 4, 5, 6, 8 or 12 drives, or an own picture (*Own…*: PNG, JPG, BMP, GIF, ICO). Choosing an icon removes the picture. Nothing is stored until Save. |
| Password | Masked. With a stored password the field shows a fixed-length mask (8 characters, not the real length; the password is not decrypted). Entering the field selects the mask, so typing replaces it. Untouched or emptied = keep the stored password. The *Delete stored password* checkbox (shown only when a password is stored) clears the mask and removes the password on Save. Without a stored password the app asks for it at shutdown and does not save it (section 6). |

Invalid input shows a message in the dialog and focuses the offending field; the dialog stays open.

### 3.4 Languages

- Supported: Czech and English. Each language has its own complete dictionary;
  no language falls back to another.
- All texts of the application – windows, menus, dialogs, state names, status lines and DSM
  error messages – come from the dictionaries.
- *Use Windows setting* (the default, nothing saved): the Windows UI language if it is in the
  list, otherwise the fallback language (English). It is evaluated at start-up and when the
  item is chosen (changing the Windows display language needs a sign-out anyway).
- Choosing a specific language saves its code; choosing *Use Windows setting* removes it.

Files (in `src/NasControl/Languages/`, embedded into the exe at build time):

| File | Content |
|---|---|
| `languages.json` | The list of languages in menu order (`code`, native `name`) and the `fallback` code |
| `cs.json`, `en.json` | One dictionary per language: a flat JSON object `"Key": "text"` |

Dictionary rules:

- Keys are identical in every dictionary. A key missing at runtime is shown as `[Key]`.
- Placeholders are written as `{name}` (e.g. `"ConfirmRemove": "Remove station \"{name}\"…"`)
  and every language must use the same placeholders for a key; their order may differ.
- `\n` is a line break.

`src/NasControl/Localization/L.cs` loads the files and exposes one typed member per key.
`tests/NasControl.Tests/LanguageTests.cs` fails the build's tests when a dictionary misses or adds
a key, has an empty text, or uses different placeholders than the fallback language, or when a window
uses a key that does not exist.

Adding a language: create `<code>.json` with all keys (copy `en.json` and translate) and add
`{ "code": "<code>", "name": "<native name>" }` to `languages.json`. No code changes are needed.
The code should be the two-letter ISO 639-1 language code, so that it matches the Windows UI
language for the default.

All dialogs of the app, including confirmations and errors, follow the language set in the app.

### 3.5 Theme

- Settings menu, *Theme*: **Use Windows setting** (default), **Light**, **Dark**. The change applies
  immediately to all open windows and is saved.
- **Use Windows setting** follows the Windows app mode (*Settings → Personalization → Colors →
  Choose your app mode*, registry value `AppsUseLightTheme`) and switches live when it changes;
  the mode in brackets in the menu item updates too.
- The colours are the same as in TasmoPanel and WinDok. The title bar follows the theme too.
- Implemented in `src/NasControl/Services/ThemeManager.cs` (colours) and `Views/Styles.xaml` (controls).

### 3.6 Check for updates

- *Check for updates…* in the settings menu is the only trigger; the app never checks in the background, and
  never downloads or installs anything.
- It reads the latest release from
  `https://api.github.com/repos/sourekv/NasControl/releases/latest` (10 s timeout; drafts and
  pre-releases are not included) and compares its tag with the version of the app as numbers.
- Up to date → a message with the current version. Newer release → a dialog with both versions
  and the buttons *Open release page* (opens the page in the browser) and *Later*.
- No connection, timeout, HTTP error or unexpected answer → a warning with the reason; the app
  keeps running.
- The request contains only the fixed application name (`User-Agent: NasControl`, required by GitHub);
  no version, user, PC or station data. As with any web request, GitHub sees the IP address.
- Implemented in `src/NasControl/Services/UpdateChecker.cs`.

## 4. Station state

Every station is checked when the app starts, every **15 seconds**, after any change to the
station list, after each action, and on F5 / Refresh. All stations are checked in parallel and
all network I/O is asynchronous, so the window never freezes. A new round does not start while
the previous one is still running.

Order of checks for one station:

1. Resolve the hostname (3 s timeout; IPv4 preferred). Failure → **Off (name not resolved)**.
2. TCP connect to the station port (2 s timeout). Success → **Running** (green).
3. ICMP ping (1.5 s timeout). Success → **Starting / Shutting down** (orange).
4. Otherwise → **Off** (grey).

Before the first result a station shows **Checking…** (light grey).
After an action the state text is **Waking…** or **Shutting down…** with an orange dot (section 3.1).

## 5. Power on (Wake-on-LAN)

1. The station must have a valid MAC address, otherwise a warning is shown.
2. If *Confirm power on* is on, a dialog shows the target broadcast address, UDP port and MAC.
3. The magic packet – 6 × `0xFF` followed by the MAC repeated 16 times (102 bytes) – is sent as a
   UDP broadcast to the station's broadcast address, port **9**, three times 100 ms apart.
4. The status line reports that the packet was sent (no dialog); the state is re-checked.

Notes for users (also in the [README](../README.md#english)): WoL must be enabled on the NAS; `255.255.255.255` leaves only
through the default network adapter, so on PCs with several adapters the subnet broadcast
(e.g. `192.168.1.255`) is more reliable; WoL works only inside the local network segment.

## 6. Shut down (Synology DSM Web API)

The app calls shutdown only through the interface `Services/IStationShutdown.cs`. Everything specific
to Synology (requests, error codes, descriptions of errors) is in `Services/Synology`; another NAS
system would be another implementation of the interface.

1. The station must have a user, otherwise a warning is shown. (The button is available only while
   the station is *Running*.)
2. If *Confirm shutdown* is on, a confirmation dialog is shown.
3. Password: the stored one is decrypted; if none is stored, the user is asked for it
   (it is used once and not saved).
4. `POST /webapi/query.cgi` – `SYNO.API.Info`, to learn the paths of `SYNO.API.Auth` and
   `SYNO.Core.System` (`auth.cgi` on older DSM, `entry.cgi` on DSM 7). On an HTTP or format error
   `entry.cgi` is used.
5. Login – `SYNO.API.Auth`, version **3**, method `login`, `session=NasControl`, `format=sid`.
   If DSM answers 403 (2-step verification required), the user is asked for the one-time code
   and the login is repeated with `otp_code`.
6. Shutdown – `POST /webapi/entry.cgi`, `SYNO.Core.System`, version **1**, method `shutdown`, `_sid`.
7. Result:
   - `success: true` → status line: "station confirmed the shutdown" (no dialog),
   - connection dropped / timeout after the request was sent → status line: "shutdown sent
     without an answer – most likely shutting down" (DSM often goes down before it replies),
   - DSM error → error dialog (section 7), followed by a best-effort logout.

Transport details:

- All requests are form-encoded POSTs, so the password never appears in a URL or in DSM access logs.
- The DSM TLS certificate is not validated (DSM ships with a self-signed certificate).
- Connect timeout 5 s, request timeout 20 s.
- The DSM account must be a member of the `administrators` group.

## 7. Error messages

DSM error codes are translated into plain-language messages in the current language:

| Code | Context | Meaning shown to the user |
|---|---|---|
| 400 | login | Wrong user name or password |
| 401 | login | Account disabled |
| 402 | login | Account not permitted to log in |
| 403 | login | 2-step verification required → code prompt |
| 404 | login | 2-step verification code rejected |
| 406 | login | 2-step verification must be set up |
| 407 | login | This PC's IP is blocked (auto block) |
| 408–410 | login | Password expired / must be changed |
| 105 | shutdown | Account is not an administrator |
| 100–107, 119 | any | Unknown error, invalid parameter, API/method/version missing, no permission, session timed out / interrupted / invalid |
| other | any | "DSM returned error code N" |

Network problems have their own messages: connection refused (DSM port closed – the station
is probably starting up or shutting down, try again in a moment), cannot connect (with the
system reason), HTTP status
error (check port and HTTPS), timeout, and "the server did not answer like the DSM Web API".

## 8. Configuration

### 8.1 Location

`%APPDATA%\NasControl\config.json`, i.e. `C:\Users\<user>\AppData\Roaming\NasControl\config.json`.
The file is created when the first change is saved (station added, setting changed).
The environment variable `NASCONTROL_CONFIG_DIR` replaces the folder, for trying the app without the
real stations.

### 8.2 Format

```json
{
  "version": 1,
  "language": "en",
  "confirmWake": true,
  "confirmShutdown": true,
  "theme": "dark",
  "stations": [
    {
      "id": "5f0c…",
      "name": "Office NAS",
      "host": "192.168.1.20",
      "port": 5001,
      "useHttps": true,
      "mac": "00:11:32:AB:CD:EF",
      "broadcastAddress": "192.168.1.255",
      "userName": "admin",
      "protectedPassword": "AQAAANCMnd8BFdERjHoAwE/Cl+sBAAAA…",
      "iconBays": 4,
      "picture": "3f2b….png"
    }
  ]
}
```

| Key | Meaning |
|---|---|
| `language` | `"cs"`, `"en"`, or missing/`null` = follow the Windows UI language. An unsupported code (e.g. `"sk"` saved by 1.2–1.4) is treated as missing. |
| `confirmWake`, `confirmShutdown` | Confirmation dialogs; missing = `true` |
| `theme` | `"light"`, `"dark"`, or missing/`null` = follow the Windows app mode |
| `protectedPassword` | DPAPI-encrypted password, Base64; empty = no stored password |
| `iconBays` | Drives of the NAS icon: 1, 2, 4, 5, 6, 8 or 12; anything else or missing = 2 |
| `picture` | File name in the `pictures` folder; missing/`null` = NAS icon |

Files written by older versions load unchanged; missing settings use the defaults and `hiddenColumns`
(1.x) is ignored.

The `pictures` folder next to `config.json` holds a copy of each chosen picture, turned upright and
scaled down to at most 320 pixels (PNG), so the original file is no longer needed. The copy is deleted
when the picture is changed or removed or the station is removed. A missing or damaged file means the
NAS icon. Pictures are never sent anywhere.

### 8.3 Saving and recovery

- Saving writes `config.json.tmp` and then replaces `config.json`, so an interrupted write never
  leaves a half-written file.
- A file that cannot be parsed is renamed to `config.json.broken-YYYYMMDD-HHMMSS`, the user is
  told, and the app starts with an empty list. The damaged file is never overwritten.
- If saving fails, the user sees the error and the in-memory change is rolled back.

## 9. Security

- Passwords are encrypted with Windows DPAPI (`ProtectedData`, `DataProtectionScope.CurrentUser`,
  with an application-specific entropy). They are never written in readable form.
- Only the same Windows user on the same PC can decrypt them. If decryption fails (file copied to
  another account or PC), the user is told to enter the password again in the station dialog.
- Decrypted passwords live only in memory for the duration of one shutdown action.
- Accepting any TLS certificate is a deliberate trade-off for self-signed DSM certificates; it
  allows a man-in-the-middle on the local network to capture the DSM password. Use the app only
  on trusted networks.

## 10. Build

```bash
dotnet test
dotnet publish src/NasControl/NasControl.csproj -c Release -o publish
```

The icon is generated by `tools/make-icon.ps1` (PowerShell 7).

## 11. Project layout

```
docs/SPECIFICATION.md         this document
screenshots/                  pictures for the README (example stations)
src/NasControl/
  Languages/languages.json    list of languages (menu order, fallback)
  Languages/cs|en.json        one dictionary per language
  Localization/L.cs           loads the dictionaries, typed access to every text
  Models/NasStation.cs        station + config model
  Services/ConfigStore.cs     config.json load/save (atomic write)
  Services/PictureStore.cs    pictures of the stations
  Services/PasswordProtector  DPAPI encrypt/decrypt
  Services/WakeOnLan.cs       magic packet
  Services/StatusProbe.cs     TCP + ping state detection
  Services/IStationShutdown   what the app needs from a NAS system to shut a station down
  Services/Synology/          its only implementation: DSM Web API (login, shutdown, logout)
  Services/UpdateChecker.cs   latest release on GitHub
  Services/ThemeManager.cs    light / dark colours, follows Windows
  ViewModels/MainViewModel    stations, actions, settings
  ViewModels/StationViewModel one card: state and what its button does
  Views/Styles.xaml           look shared with TasmoPanel and WinDok
  Views/MainWindow.xaml       main window with the cards
  Views/StationDialog.xaml    add/edit dialog
  Views/InputDialog.xaml      password / 2FA prompt
  Views/MessageDialog.xaml    messages and questions
tests/NasControl.Tests/       tests (dictionaries, station dialog, pictures, card states, shutdown, update check)
```

To add a language, copy `en.json` to `<code>.json`, translate it and add the language to
`languages.json` (section 3.4). The icon of the app is generated by `tools/make-icon.ps1` (PowerShell 7).
