# Wireless Controller Hub for Windows

A Windows companion app for discovering and pairing Bluetooth controllers, checking Windows controller visibility, and saving controller and desktop input profiles.

> **Current scope:** Bluetooth pairing is handled by Windows. Controller tuning profiles are saved and can be previewed inside the app; live remapping or sensitivity changes inside games are not yet implemented.

## At a glance

- Windows 10 version 2004 (build 19041) or later, and Windows 11
- Built-in Bluetooth or a compatible USB Bluetooth adapter
- Windows x64 self-contained build
- Controller families identified when Windows exposes recognizable device information: PS5 DualSense, PS4 DualShock, Xbox, and other HID/gamepad devices
- Per-game controller profiles and saved mouse/keyboard preference profiles

## Download the app

1. Open the repository's [Actions page](https://github.com/tulixpro/Ps5-wirelles-PC-Programm-/actions).
2. Select the newest successful **Build Windows app** run on the `main` branch.
3. In **Artifacts**, download `DualSenseWireless-Windows-x64`.
4. Extract the ZIP and start `DualSenseWireless.exe`.

Only download builds from this repository. Windows may show its normal security prompts; review the publisher and file before choosing whether to run it. The app does not silently install controller drivers.

## Pair a controller over Bluetooth

### 1. Prepare Windows

- Turn on Bluetooth in **Settings → Bluetooth & devices**.
- Make sure the PC has a working Bluetooth radio. If it does not, a compatible USB Bluetooth adapter is required.
- Disconnect the controller from another device if it keeps reconnecting there.

### 2. Put the controller into pairing mode

- **PS5 DualSense:** hold **Create** and **PS** until the light bar flashes.
- **PS4 DualShock 4:** hold **Share** and **PS** until the light bar flashes.
- **Xbox Wireless Controller:** press and hold the controller's **Pair** button until the Xbox light flashes. The exact button location varies by model.

### 3. Pair from Wireless Controller Hub

1. Open the app and choose the **Controller** workspace.
2. Start the Bluetooth scan and wait for nearby devices to appear.
3. Select the controller in the nearby-device list.
4. Choose **Pair selected device**.
5. Complete any confirmation Windows displays.
6. Refresh the controller list in the app.

The app uses Windows Bluetooth discovery and pairing APIs. Windows remains responsible for radio communication, authentication, and confirmation dialogs. The app cannot make a controller discoverable if it is not in pairing mode or add Bluetooth hardware to a PC.

## Troubleshooting

- **Controller does not appear:** confirm Windows Bluetooth is on, the controller light is flashing, and the controller is not already connected to another device. Try scanning again.
- **Pairing is rejected or times out:** remove an old/stale pairing from Windows Bluetooth settings, restart pairing mode, then try again.
- **Paired but not listed as a game controller:** refresh the app and open the Windows Game Controllers panel (`joy.cpl`) to check whether Windows exposes it.
- **Game does not respond:** confirm the game supports that controller type. Some PC games require Steam Input or the controller manufacturer's supported software.
- **No Bluetooth option on the PC:** check Device Manager and Windows Bluetooth settings; a compatible Bluetooth adapter may be needed.

Controller and adapter behavior varies by model, Windows version, and Bluetooth driver. Pairing successfully does not guarantee every game will support every controller.

## Controller profiles and tuning

The **Personalisieren** area and game profiles provide app-side settings such as:

- Stick sensitivity
- Stick deadzone
- Response curve presets
- Fine aiming / stick-response preference
- Per-game profile selection and saving
- Button-mapping preferences
- Vibration preference

Profiles are stored locally under:
`%LOCALAPPDATA%\\WirelessControllerHub\\profiles.json`

The app includes a simulated stick preview to demonstrate the selected response curve.

**Important limitation:** these values are currently saved and previewed inside the app. They are not yet applied to live controller input or injected into games. Button mappings and vibration are preferences only; they do not currently remap buttons in games or change controller vibration. The fine-aim setting is not aim assist, does not detect opponents, and does not move the aim automatically. No controller firmware is rewritten.

A future live-input feature would need a supported input/output integration and, depending on its design, explicit driver installation and user consent. This release does not install such a driver.

## Mouse and keyboard profiles

The app can save mouse pointer sensitivity/acceleration preferences and keyboard repeat-rate/repeat-delay preferences under:
`%LOCALAPPDATA%\\WirelessControllerHub\\input-settings.json`

These are app-side preferences only. They do not change Windows-wide mouse or keyboard settings and are not applied to games.

## Build from source

Install the .NET 8 SDK, then run in PowerShell:

```powershell
dotnet publish .\\DualSenseWireless\\DualSenseWireless.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The executable is written to:
`DualSenseWireless\\bin\\Release\\net8.0-windows10.0.26100.0\\win-x64\\publish\\DualSenseWireless.exe`

GitHub Actions builds a Windows x64 ZIP artifact on pushes to the repository.

## Compatibility and disclaimer

This project does not guarantee compatibility with every controller, adapter, or game. It does not currently emulate XInput, modify controller firmware, apply live game remapping, or control adaptive triggers/haptics. A Bluetooth controller generally cannot power on a fully shut-down PC; wake support depends on the motherboard, firmware, adapter, and power state.

Independent community software; not affiliated with or endorsed by Sony Interactive Entertainment, Microsoft, Nintendo, Valve, or 8BitDo. Product names are trademarks of their respective owners.


## Xbox Firmware Lab (sicherer Entwicklungsstand)

Die App enthält jetzt einen **Xbox Firmware Lab**-Tab mit einem Offline-Protokolltest. Er übernimmt die aktuellen Profilwerte (Empfindlichkeit, Deadzone, Reaktionskurve und Vibrationspräferenz), validiert sie, serialisiert ein kleines Testpaket und zeigt dessen SHA-256-Hash. Der Test läuft ausschließlich lokal im Arbeitsspeicher.

**Wichtig:** Das ist noch keine installierbare Firmware. Für handelsübliche Xbox-Controller gibt es keine allgemeine, öffentlich unterstützte Schnittstelle zum Installieren beliebiger Drittanbieter-Firmware. Der Lab-Bereich schreibt nichts auf den Controller und spricht keinen Bootloader an. Der Gerätestatus nutzt nur die vorhandene Windows-Geräteerkennung; ein erkannter Controller bedeutet nicht, dass er Firmware-Updates akzeptiert.

Die Architektur und Sicherheitsphasen sind unter [firmware/xbox-firmware-lab.md](firmware/xbox-firmware-lab.md) beschrieben. Ein SHA-256-Hash prüft die Integrität eines Pakets, ersetzt aber keine kryptografische Signatur. Ein echter Updater für eigene, dokumentierte Testhardware benötigt signierte Images, Geräteprüfung, Rollback-Schutz und einen Recovery-Pfad.


### Erweiterte Xbox-Profilwerte und Akkuanzeige

Der Controller-Bereich bietet zusätzliche lokale Profilregler für linke/rechte Trigger-Deadzone, Stick-Maximalbereich und Eingabe-Glättung. Diese Werte werden zusammen mit dem ausgewählten Profil auf dem PC gespeichert und in das Offline-Testpaket des Xbox Firmware Lab aufgenommen. Sie werden noch nicht auf einen Xbox-Originalcontroller geschrieben und wirken nicht automatisch in Spielen.

Im Tab **Verbinden** fragt die App jetzt zusätzlich die von Windows registrierten Batterie-Endpunkte ab und zeigt Prozentwerte nur dann an, wenn Windows für einen als Controller erkannten Endpunkt Rest- und Vollkapazität meldet. Bei vielen Controllern oder Verbindungstypen stellt Windows keinen solchen Endpunkt bereit; dann zeigt die App ausdrücklich „nicht verfügbar“ statt einen Wert zu schätzen. Der Akku des PCs wird nicht als Controller-Akku ausgegeben. Die Anzeige ist eine read-only Windows-Abfrage und noch kein universeller Akku-Leser für jedes Modell.


## Controller Studio

Der neue Tab **Controller Studio** bietet lokale, getrennte Profilbereiche für:

- **Sticks:** linke/rechte Deadzone, Maximalbereich und Glättung.
- **Trigger:** linke/rechte Deadzone und Empfindlichkeit.
- **Vibration:** getrennte Profilwerte für links/rechts und Trigger-Effekte.
- **Weitere:** Platzhalter-Profilwerte für Bewegungssteuerung, Reaktionskurve und Tastenwiederholung.

Die Werte werden in `%LOCALAPPDATA%\\WirelessControllerHub\\controller-studio.json` gespeichert. Sie sind derzeit Konfigurationsprofile und wirken nicht direkt auf Xbox-Originalhardware oder in Spielen. Insbesondere können Vibrations- und Bewegungsfunktionen nur dann tatsächlich gesteuert werden, wenn das konkrete Gerät und eine dokumentierte Schnittstelle diese Funktionen unterstützen.


## 3D Controller Creator

Der Tab **3D Controller Creator** enthält einen lokalen Controller-Designer mit einer animierten Explosionsansicht. Gehäuse, Akku, Sticks, D-Pad, Aktionstasten, Trigger und Schultertasten lassen sich in der Konzeptansicht auswählen. Entwürfe können mit Farb-, Oberflächen- und Detailgrad-Einstellungen kostenlos lokal gespeichert werden.

Hinweis: Die aktuelle Darstellung ist ein interaktives 3D-Stil-Konzeptmodell, kein maßstabsgetreues CAD-Modell und keine Fertigungsdatei. Gespeicherte Designs verändern keine angeschlossene Controller-Hardware.


## Energiespar-Profil

Im Controller Studio gibt es jetzt ein **Energiespar-Profil**. Es setzt die lokal gespeicherten Empfehlungen für Vibration und Bewegungssteuerung herunter. Das ist zunächst ein Profil innerhalb der App und keine garantierte Änderung des Stromverbrauchs oder der Laufzeit eines angeschlossenen Controllers. Eine echte Hardware-Steuerung ist nur mit einer dokumentierten, vom jeweiligen Controller unterstützten Schnittstelle möglich.

## Controller Explorer und GitHub Pages

Unter `docs/index.html` liegt die kostenlose Controller-Übersichtsseite. Sie zeigt DualShock 4, DualSense (PS5), Xbox Wireless, Nintendo Switch Pro und generische XInput-Controller, ihre Verbindungsmöglichkeiten und den tatsächlichen Funktionsumfang des Projekts. Die Customize-Ansicht bietet ein interaktives Konzeptmodell mit Explosionsansicht und auswählbaren Teilen.

Der Workflow `.github/workflows/pages.yml` veröffentlicht die Seite über GitHub Pages, sobald Änderungen an `docs/` oder dem Pages-Workflow auf `main` eingehen. Falls GitHub Pages für dieses Repository noch nicht aktiviert ist, muss in **Settings → Pages → Build and deployment → Source** einmalig **GitHub Actions** ausgewählt werden. Danach lautet die Projektadresse voraussichtlich:

`https://tulixpro.github.io/Ps5-wirelles-PC-Programm-/`

## Firmware-Kompatibilität

Dieses Projekt liefert keine eigene flashbare Firmware für DualShock 4, DualSense, Xbox- oder Switch-Originalcontroller. Die Geräte verwenden unterschiedliche proprietäre Firmware- und Updateverfahren. Für Xbox existiert weiterhin nur die Offline-Sandbox zum Prüfen von Konfigurationsdaten; sie schreibt nichts auf Hardware. Die Website kennzeichnet diese Einschränkung ausdrücklich.
