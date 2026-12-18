# Wireless Controller Hub for Windows

A Windows desktop companion for connecting Bluetooth controllers, checking Windows detection, and saving controller preference profiles.

## Supported platform
- Windows 10 and Windows 11
- Built-in Bluetooth or a compatible USB Bluetooth adapter

## Connect a controller
1. Turn on Bluetooth in Windows.
2. Open **Wireless Controller Hub** and select **Bluetooth verbinden**.
3. Put the controller into its Bluetooth pairing mode (the button combination differs by model; follow the manufacturer's instructions).
4. In Windows, choose **Add device → Bluetooth** and select the controller.
5. Return to the app and choose **Geräte suchen**.

The app launches Windows' native Bluetooth pairing experience. Windows handles device discovery, authentication and pairing. This avoids pretending that every controller can be paired through one universal Bluetooth protocol. The app then scans Windows Plug-and-Play devices for recognizable controller names.

## Controller profiles
The **Personalisieren** tab currently lets you create and save local preference profiles containing:
- Stick sensitivity preference
- Stick deadzone preference
- Vibration preference
- Response curve preference (linear, soft, direct)
- Profile name/preset

Profiles are saved under \`%LOCALAPPDATA%\\WirelessControllerHub\\profile.json\`.

**Current limitation:** these values are stored as preferences only. They do not yet modify the controller's raw input, vibration motor, firmware, or settings inside games. Applying them requires a supported controller-specific API or a compatible virtual-controller/input driver. Support varies by model; the app must not claim unsupported settings are applied.

## Device checks
- Recognizes common controller families when Windows exposes a recognizable device name (DualSense, DualShock, Xbox, 8BitDo, Switch Pro and other HID/gamepad devices).
- Shows the connection bus when Windows exposes it.
- Opens the Windows Game Controllers panel (\`joy.cpl\`) for testing.

## Compatibility limits
This app does not guarantee every controller works with every game. It does not install drivers, emulate XInput, or remap live controller input. Some games need Steam Input or manufacturer software. Controller and Bluetooth adapter must support compatible Bluetooth profiles.

## Build
Install the .NET 8 SDK and run in PowerShell:

\`\`\`powershell
dotnet publish .\\DualSenseWireless\\DualSenseWireless.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
\`\`\`

The executable is written to:
\`DualSenseWireless\\bin\\Release\\net8.0-windows\\win-x64\\publish\\DualSenseWireless.exe\`

GitHub Actions also builds a Windows x64 ZIP artifact on pushes. Open **Actions → Build Windows app → DualSenseWireless-Windows-x64** to download it after the workflow completes.

## Starting the PC with a controller
A Bluetooth controller generally cannot power on a fully shut-down PC. Wake support depends on the motherboard, firmware, adapter and power state. Wake-on-LAN is a separate feature and is not equivalent to Bluetooth controller power-on.

## Disclaimer
Independent community software; not affiliated with or endorsed by Sony Interactive Entertainment, Microsoft, Nintendo, Valve or 8BitDo. Product names are trademarks of their respective owners.
