# NAS Control – Application Specification

Version 1.8 · Windows 10/11 desktop application for powering Synology NAS stations on and off.

## 1. Purpose and scope

NAS Control lets one Windows user manage several Synology NAS stations from a single window:

- see at a glance whether each station is running, starting / shutting down, or off,
- power a station on with Wake-on-LAN,
- shut a station down cleanly through the DSM Web API.

Out of scope: anything else DSM offers (file access, updates, monitoring beyond reachability),
remote access across the internet, multiple Windows users sharing one configuration.

## 2. Platform and distribution

| Item | Value |
|---|---|
| OS | Windows 10 or 11, x64 |
| Technology | .NET 10, Windows Forms |
| Distribution | One self-contained `NasControl.exe` (~63 MB); no runtime installation required |
| Icon | Embedded application icon, so the exe can be pinned to the taskbar |
| DPI | Per-monitor DPI aware (PerMonitorV2) |
| Installation | None – copy the exe anywhere and run it |

## 3. User interface

### 3.1 Main window

From top to bottom:

1. **Menu bar** – *App*, *Stations* and *Settings* menus (section 3.2).
2. **Toolbar** – Add, Edit, Remove | **Power on**, **Shut down** | Refresh. The button texts stay
   short so the toolbar does not change width; the tooltips of Edit, Remove, Power on and
   Shut down name the selected station (e.g. *Power on "diskstation" with Wake-on-LAN*).
3. **Station list** – one row per station, columns:

   | Column | Content | Visibility |
   |---|---|---|
   | State | Coloured dot + text (section 4) | always |
   | Name | User-chosen name | always |
   | DSM address | `http(s)://host:port/` | optional, shown by default |
   | MAC address | Normalised `AA:BB:CC:DD:EE:FF`, or `—` | optional, shown by default |
   | User | DSM account, or `—` | optional, hidden by default |

   The last visible column stretches to the window width.

4. **Status bar** – two parts:
   - left: the result of the last successful power on / shutdown, prefixed with the time
     (`HH:mm`). It stays until the next action; the full text is also in the tooltip.
   - right: time of the last state check and how many stations are running,
     or "Checking stations…" while a check runs.

   Successful actions are reported only here, without a dialog. Errors and warnings always
   open a dialog that has to be confirmed.

Right-clicking a row selects it and opens a context menu: Power on, Shut down | Edit, Remove |
Add station. The station items name the station, as in the *Stations* menu. Right-clicking an
empty area clears the selection, so only Add station is available.
Double-clicking a row opens the edit dialog.

Keyboard: **F5** refresh, **Ins** add, **Enter** edit, **Del** remove (the last two when the list has focus).

Edit, Remove, Power on and Shut down are disabled when no station is selected or while an
action is running for the selected station. Shut down is also disabled while the selected
station's last known state is *Off*.

### 3.2 Menus

**App**: Check for updates… (section 3.6) | Exit.

**Stations** – general commands first, then the commands for the selected station:

```
Add station…                 Ins
Refresh all                  F5
─────────────────────────────────
Power on "diskstation"
Shut down "diskstation"
─────────────────────────────────
Edit "diskstation"…          Enter
Remove "diskstation"         Del
```

The station items carry the name of the selected station, so it is clear what they act on.
Names longer than 30 characters are shortened with "…". With no station selected the items
show only the action (Power on, Shut down, Edit…, Remove) and are disabled.

**Settings**:

| Item | Behaviour | Default |
|---|---|---|
| Language → Use Windows setting / Čeština / English | Switches all texts immediately, no restart. The active choice is checked (section 3.4). | Use Windows setting |
| Theme → Use Windows setting / Light / Dark | Switches the colours immediately (section 3.5). | Use Windows setting |

Both submenus start with *Use Windows setting (current value)*, e.g. *Use Windows setting
(Čeština)* or *Use Windows setting (dark)*, followed by a separator and the fixed choices.
The value in brackets is what the Windows setting currently resolves to.
| Visible columns → DSM address / MAC address / User | Checked = column shown. The list is rebuilt immediately; the selection is kept. | Address and MAC shown, User hidden |
| Confirm power on | Checked = ask before sending Wake-on-LAN | On |
| Confirm shutdown | Checked = ask before shutting a station down | On |

All settings are saved to the configuration file immediately.

### 3.3 Station dialog (Add / Edit)

| Field | Rules |
|---|---|
| Name | Required |
| IP address / hostname | Required, no spaces, no `/` (no `http://`, no port) |
| DSM port | 1–65535. Default 5001. |
| Use HTTPS | Default on. Toggling switches the port between 5000 and 5001 if it is at the other default. |
| MAC address | Optional (required only for Power on). 12 hex digits; separators `:` `-` `.` or none. Stored as `AA:BB:CC:DD:EE:FF`. |
| Broadcast address | IPv4. Empty means `255.255.255.255`. |
| User | DSM account used for shutdown |
| Password | Masked. With a stored password the field shows a fixed-length mask (8 characters, not the real length; the password is not decrypted). Entering the field selects the mask, so typing replaces it. Untouched or emptied = keep the stored password. The *Delete stored password* checkbox (shown only when a password is stored) clears the mask and removes the password on Save. Without a stored password the app asks for it at shutdown and does not save it (section 6). |

Invalid input shows a message and focuses the offending field; the dialog stays open.

### 3.4 Languages

- Supported: Czech and English. Each language has its own complete dictionary;
  no language falls back to another.
- All texts of the application – windows, menus, dialogs, state names, status bar and DSM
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
- `&` before a letter in menu texts marks the keyboard access key (Alt+letter).
- `\n` is a line break.

`src/NasControl/Localization/L.cs` loads the files and exposes one typed member per key.
`tests/NasControl.Tests/LanguageTests.cs` fails the build's tests when a dictionary misses or adds
a key, has an empty text, or uses different placeholders than the fallback language.

Adding a language: create `<code>.json` with all keys (copy `en.json` and translate) and add
`{ "code": "<code>", "name": "<native name>" }` to `languages.json`. No code changes are needed.
The code should be the two-letter ISO 639-1 language code, so that it matches the Windows UI
language for the default.

The buttons of standard Windows message boxes (Yes / No / OK) come from Windows and follow
the Windows display language, not the application setting.

### 3.5 Theme

- *Settings → Theme*: **Use Windows setting** (default), **Light**, **Dark**. The change applies
  immediately to all open windows and is saved.
- **Use Windows setting** follows the Windows app mode (*Settings → Personalization → Colors →
  Choose your app mode*, registry value `AppsUseLightTheme`) and switches live when it changes;
  the mode in brackets in the menu item updates too.
- Light is the standard Windows look.
- Dark: dark title bar (DWM immersive dark mode, Windows 10 2004+ / 11), dark menus, toolbar and
  status bar (custom renderer), dark list (rows and header drawn by the app, Windows dark scroll
  bars), dark input fields, buttons and check boxes in the dialogs.
- Implemented in `src/NasControl/UI/Theme.cs` (palette, renderer) and `MainForm` (list drawing).
- Limitations: standard Windows message boxes (confirmations, errors) are drawn by Windows and
  stay light; the up/down arrows of the port field stay light.

### 3.6 Check for updates

- *App → Check for updates…* is the only trigger; the app never checks in the background, and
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
2. TCP connect to the DSM port (2 s timeout). Success → **Running** (green).
3. ICMP ping (1.5 s timeout). Success → **Starting / Shutting down** (orange).
4. Otherwise → **Off** (grey).

Before the first result a station shows **Checking…** (light grey).
While an action runs the state text is replaced by **Waking…** or **Shutting down…**.

## 5. Power on (Wake-on-LAN)

1. The station must have a valid MAC address, otherwise a warning is shown.
2. If *Confirm power on* is on, a Yes/No dialog (default No) shows the target broadcast address,
   UDP port and MAC, and warns when the station is already running.
3. The magic packet – 6 × `0xFF` followed by the MAC repeated 16 times (102 bytes) – is sent as a
   UDP broadcast to the station's broadcast address, port **9**, three times 100 ms apart.
4. The status bar reports that the packet was sent (no dialog); the state is re-checked.

Notes for users (also in the README): WoL must be enabled in DSM; `255.255.255.255` leaves only
through the default network adapter, so on PCs with several adapters the subnet broadcast
(e.g. `192.168.1.255`) is more reliable; WoL works only inside the local network segment.

## 6. Shut down (DSM Web API)

1. If the last known state is *Starting / Shutting down* (ping answers, DSM port closed), a
   warning says the station is starting up or shutting down and to try again in a moment;
   nothing is sent. *Off* cannot get here (the command is disabled).
   The station must have a user, otherwise a warning is shown.
2. If *Confirm shutdown* is on, a Yes/No dialog (warning icon, default No) is shown.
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
   - `success: true` → status bar: "station confirmed the shutdown" (no dialog),
   - connection dropped / timeout after the request was sent → status bar: "shutdown sent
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

### 8.2 Format

```json
{
  "version": 1,
  "language": "en",
  "confirmWake": true,
  "confirmShutdown": true,
  "theme": "dark",
  "hiddenColumns": [ "user" ],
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
      "protectedPassword": "AQAAANCMnd8BFdERjHoAwE/Cl+sBAAAA…"
    }
  ]
}
```

| Key | Meaning |
|---|---|
| `language` | `"cs"`, `"en"`, or missing/`null` = follow the Windows UI language. An unsupported code (e.g. `"sk"` saved by 1.2–1.4) is treated as missing. |
| `confirmWake`, `confirmShutdown` | Confirmation dialogs; missing = `true` |
| `theme` | `"light"`, `"dark"`, or missing/`null` = follow the Windows app mode |
| `hiddenColumns` | Hidden optional columns: `"address"`, `"mac"`, `"user"`; missing = `["user"]` |
| `protectedPassword` | DPAPI-encrypted password, Base64; empty = no stored password |

Files written by older versions (without these settings) load unchanged with the defaults.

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
