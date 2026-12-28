# NAS Control

[English](#english) | [Česky](#česky)

## English

Small Windows 10/11 desktop app for powering several NAS stations on and off with one button.
The user interface is in English or Czech.

![Main window with three stations](screenshots/main_en.png)

### What it does

- Every station has a card with its state: **Running**, **Starting / Shutting down** or **Off**. The state is refreshed every 15 seconds.
- One button per station: it turns a station that is off on (Wake-on-LAN) and shuts a running station down cleanly.
- After either action the button waits until the station gets there (3 minutes at most), so the command is not sent twice by accident.
- Look of each card: a NAS icon with 1, 2, 4, 5, 6, 8 or 12 drives, or your own picture.
- Light and dark theme, English and Czech; both follow Windows unless you choose otherwise.

### Compatibility

| Function | Works with |
|---|---|
| Power on | any device with Wake-on-LAN |
| State | any device with an open TCP port (set it as the port of the station) |
| Shut down | Synology NAS (DSM) |

Tested only with Synology NAS stations.

### Installation

1. Download `NasControl.exe` from the [latest release](https://github.com/sourekv/NasControl/releases/latest).
2. Copy it anywhere and start it. Nothing is installed and no .NET runtime is needed. The file is not signed, so Windows may ask you to confirm the first start.

To update, close the app and replace the file. Your stations and settings are kept.

### Preparing the NAS

- **Power on:** enable Wake-on-LAN. On Synology: *Control Panel, Hardware & Power, General, Enable WOL on LAN*.
- **Shut down:** you need a DSM account that is a member of the `administrators` group. If it uses 2-step verification, the app asks for the code.
- **MAC address:** on Synology it is in *Control Panel, Info Center, Network*.

### Adding a station

Click the plus button at the top right (or press Ins), fill in the form and save it.

![Station dialog](screenshots/station_en.png)

| Field | What to enter |
|---|---|
| Name | Any name, shown on the card |
| IP address / hostname | Address of the NAS without `http://` and without the port |
| Port, Use HTTPS | Synology uses 5001 with HTTPS and 5000 without it |
| MAC address | Needed only for power on |
| Broadcast address | The broadcast address of your network, e.g. `192.168.1.255`, is the most reliable |
| User, Password | Needed only for shutdown. If you leave the password empty, the app asks for it every time and does not save it. |
| Icon / picture | An icon, or *Own…* picture (PNG, JPG, BMP, GIF, ICO). A PNG with a transparent background looks best. |

To change or remove a station, use the pencil and the bin on its card or the right-click menu.

### Settings

The gear at the top right opens the language, the theme, the confirmations and the update check.

With *Confirm shutdown* turned off, one click on the button shuts the station down immediately.

*Check for updates…* compares your version with the latest release on GitHub and offers to open its page. It runs only when you choose it, downloads nothing and sends no data about you, your PC or your stations. The rest of the app does not connect to the internet.

### If something does not work

- **The station does not power on:** check the MAC address and that Wake-on-LAN is enabled on the NAS. If the PC has several network adapters (VPN, virtual network, Wi-Fi and cable), enter the broadcast address of your network instead of `255.255.255.255`. Wake-on-LAN works only inside the local network.
- **The card shows Starting / Shutting down all the time:** the station answers, but not on the port you entered. Check the port.
- **Shutdown reports insufficient permission:** the account is not a member of the `administrators` group.
- **The stored password cannot be decrypted:** the settings come from another PC or Windows account. Enter the password again.

### Settings file and passwords

Everything is stored in `%APPDATA%\NasControl`: the stations and settings in `config.json`, smaller copies of your pictures in `pictures` and the size and position of the window in `window.json`.

Passwords are encrypted with Windows (DPAPI) and only the same Windows user on the same PC can decrypt them. The app accepts the self-signed certificate of the NAS, so use it only in a network you trust.

### Building from source

You need the .NET 10 SDK. The result is a single file, `publish/NasControl.exe`.

```bash
dotnet test
```

```bash
dotnet publish src/NasControl/NasControl.csproj -c Release -o publish
```

The behaviour in detail and the structure of the project are in the [specification](docs/SPECIFICATION.md).

## Česky

Malá aplikace pro Windows 10/11, která jedním tlačítkem zapíná a vypíná několik stanic NAS.
Uživatelské rozhraní je v češtině nebo angličtině.

![Hlavní okno se třemi stanicemi](screenshots/main_cs.png)

### Co umí

- Každá stanice má kartu se stavem: **Běží**, **Startuje / Vypíná se** nebo **Vypnutá**. Stav se obnovuje každých 15 sekund.
- Jedno tlačítko pro každou stanici: vypnutou zapne (Wake-on-LAN), běžící korektně vypne.
- Po zapnutí i vypnutí tlačítko čeká, až se stanice dostane do cílového stavu (nejvýš 3 minuty), takže se příkaz omylem nepošle dvakrát.
- Vzhled karty: ikona NASu s 1, 2, 4, 5, 6, 8 nebo 12 disky, nebo vlastní obrázek.
- Světlý a tmavý motiv, čeština a angličtina; obojí se řídí nastavením Windows, pokud nezvolíte jinak.

### S čím funguje

| Funkce | Funguje s |
|---|---|
| Zapnutí | jakékoli zařízení s Wake-on-LAN |
| Stav | jakékoli zařízení s otevřeným TCP portem (zadává se jako port stanice) |
| Vypnutí | Synology NAS (DSM) |

Vyzkoušeno jen se stanicemi Synology NAS.

### Instalace

1. Stáhněte `NasControl.exe` z [posledního vydání](https://github.com/sourekv/NasControl/releases/latest).
2. Zkopírujte ho kamkoli a spusťte. Nic se neinstaluje a .NET není potřeba. Soubor není podepsaný, takže Windows mohou při prvním spuštění chtít potvrzení.

Při aktualizaci aplikaci zavřete a soubor nahraďte. Stanice i nastavení zůstanou.

### Příprava NASu

- **Zapínání:** povolte Wake-on-LAN. Na Synology: *Ovládací panel, Hardware a napájení, Obecné*, volba povolení WOL pro síť LAN.
- **Vypínání:** potřebujete účet DSM, který je členem skupiny `administrators`. Pokud používá dvoufázové ověření, aplikace si řekne o kód.
- **MAC adresa:** na Synology ji najdete v *Ovládacím panelu, Informační centrum, Síť*.

### Přidání stanice

Klepněte na tlačítko plus vpravo nahoře (nebo stiskněte Ins), vyplňte formulář a uložte ho.

![Okno stanice](screenshots/station_cs.png)

| Pole | Co zadat |
|---|---|
| Název | Libovolný název, zobrazí se na kartě |
| IP adresa / hostname | Adresa NASu bez `http://` a bez portu |
| Port, Použít HTTPS | Synology používá 5001 s HTTPS a 5000 bez něj |
| MAC adresa | Potřebná jen pro zapnutí |
| Broadcast adresa | Nejspolehlivější je broadcast adresa vaší sítě, např. `192.168.1.255` |
| Uživatel, Heslo | Potřebné jen pro vypnutí. Když heslo nevyplníte, aplikace se na něj pokaždé zeptá a neuloží ho. |
| Ikona / obrázek | Ikona, nebo *Vlastní…* obrázek (PNG, JPG, BMP, GIF, ICO). Nejlépe vypadá PNG s průhledným pozadím. |

Stanici upravíte nebo odeberete tužkou a košem na její kartě nebo v nabídce pravého tlačítka.

### Nastavení

Ozubené kolečko vpravo nahoře otevře jazyk, motiv, potvrzování a kontrolu aktualizací.

Když je *Potvrzovat vypnutí* vypnuté, jedno klepnutí na tlačítko stanici rovnou vypne.

*Zkontrolovat aktualizace…* porovná vaši verzi s posledním vydáním na GitHubu a nabídne otevření jeho stránky. Spouští se jen na váš pokyn, nic nestahuje a neposílá žádné údaje o vás, počítači ani stanicích. Zbytek aplikace se k internetu nepřipojuje.

### Když něco nefunguje

- **Stanice se nezapne:** zkontrolujte MAC adresu a jestli je na NASu povolený Wake-on-LAN. Pokud má počítač víc síťových adaptérů (VPN, virtuální síť, Wi-Fi a kabel), zadejte místo `255.255.255.255` broadcast adresu vaší sítě. Wake-on-LAN funguje jen uvnitř místní sítě.
- **Karta pořád ukazuje Startuje / Vypíná se:** stanice odpovídá, ale ne na zadaném portu. Zkontrolujte port.
- **Vypnutí hlásí nedostatečné oprávnění:** účet není členem skupiny `administrators`.
- **Uložené heslo nejde dešifrovat:** nastavení pochází z jiného počítače nebo účtu Windows. Zadejte heslo znovu.

### Soubor s nastavením a hesla

Všechno je uložené v `%APPDATA%\NasControl`: stanice a nastavení v `config.json`, zmenšené kopie obrázků ve složce `pictures` a velikost a poloha okna v `window.json`.

Hesla šifrují Windows (DPAPI) a dešifrovat je může jen stejný uživatel Windows na stejném počítači. Aplikace přijímá certifikát, který si NAS podepsal sám, proto ji používejte jen v síti, které důvěřujete.

### Sestavení ze zdrojového kódu

Potřebujete .NET 10 SDK. Výsledkem je jediný soubor `publish/NasControl.exe`.

```bash
dotnet test
```

```bash
dotnet publish src/NasControl/NasControl.csproj -c Release -o publish
```

Podrobný popis chování a uspořádání projektu je ve [specifikaci](docs/SPECIFICATION.md) (anglicky).

## License

Copyright (C) 2026 Vladimir Sourek

This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public License as published by the Free Software Foundation, version 3 of the License. It is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See [LICENSE](LICENSE) for the full text.

The license applies to all versions, including the releases up to 1.7.0 that were published before this notice was added.

## AI Disclosure

This project was developed with the assistance of AI tools (Anthropic's Claude), including help with code, documentation, and commit messages. All AI-generated output was reviewed and tested by the author, who remains responsible for the final result.

The software is provided "as is", without warranty of any kind. Because parts of it were AI-assisted, it may contain errors or unexpected behavior. Test it carefully before relying on it.

Projekt vznikl s pomocí nástrojů AI (Claude od Anthropic), včetně pomoci s kódem, dokumentací a commitovými zprávami. Všechny výstupy AI autor zkontroloval a vyzkoušel a za konečný výsledek odpovídá on.

Software je poskytován „tak, jak je“, bez jakékoli záruky. Protože jeho části vznikly s pomocí AI, může obsahovat chyby nebo se chovat neočekávaně. Než se na něj spolehnete, pečlivě ho vyzkoušejte.
