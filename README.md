# Wireless Controller Hub for Windows

A Windows desktop companion for native Bluetooth pairing, Windows controller detection, and local controller tuning profiles.

## Supported platform
- Windows 10 version 2004 (build 19041) or later, and Windows 11
- Built-in Bluetooth or a compatible USB Bluetooth adapter
- Self-contained Windows x64 publish (no separate .NET runtime installation required)

## Bluetooth discovery and pairing
1. Turn on Bluetooth in Windows.
2. Put the controller into Bluetooth pairing mode (the button combination differs by model; follow the manufacturer's instructions).
3. Open **Wireless Controller Hub** and select **Bluetooth-Geräte suchen**.
4. Select the controller in **Bluetooth-Geräte in Reichweite** and choose **Ausgewähltes Gerät koppeln**.
5. Windows handles any required confirmation and authentication UI.
6. Select **Controller aktualisieren** to refresh the list of devices currently exposed by Windows.

The app uses the Windows Bluetooth device selector and `DeviceInformation.Pairing.PairAsync()`. Windows remains responsible for Bluetooth authentication and the pairing ceremony. This is native Windows pairing, not a custom Bluetooth radio implementation. If the PC has no Bluetooth hardware, software alone cannot add Bluetooth capability; a compatible adapter is required.

The discovery list focuses on nearby, not-yet-paired Bluetooth devices. A controller must be in pairing mode and visible to Windows to appear. Discovery and pairing behavior can vary by controller and Bluetooth adapter.

## Controller tuning profiles
The **Personalisieren** tab currently provides:
- Sensitivity from 1 to 10
- Stick deadzone from 0% to 30%
- Linear, soft, and direct response curves
- A simulated stick-input preview that calculates the transformed output
- Profile presets (Standard, Präzision, Schnelle Reaktion, Custom)
- Editable A/B/X/Y-to-button mapping preferences saved in each profile
- A vibration preference value

Profiles are saved under `%LOCALAPPDATA%\\WirelessControllerHub\\profiles.json`.

**Important current limitation:** the stick math and button mappings are saved and the axis transformation is demonstrated in a simulated preview. They are not yet injected into games or written to controller firmware. The preview is not a live controller signal. Vibration is currently only a saved preference. A separate supported input interception and virtual-controller output layer is required before these settings can affect games. No driver is silently installed.

## Device checks
- Uses Windows Plug-and-Play information to recognize common controller families when Windows exposes a recognizable device name (DualSense, DualShock, Xbox, 8BitDo, Switch Pro and other HID/gamepad devices).
- Shows the connection bus when Windows exposes it.
- Opens the Windows Game Controllers panel (`joy.cpl`) for testing.

## Compatibility limits
This app does not guarantee every controller works with every game. It does not currently emulate XInput, remap live controller input, modify firmware, or control adaptive triggers / haptics. Some games need Steam Input or manufacturer software. Controller and Bluetooth adapter must support compatible Bluetooth profiles.

## Build
Install the .NET 8 SDK and run in PowerShell:

```powershell
dotnet publish .\\DualSenseWireless\\DualSenseWireless.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The executable is written to:
`DualSenseWireless\\bin\\Release\\net8.0-windows10.0.26100.0\\win-x64\\publish\\DualSenseWireless.exe`

GitHub Actions builds a Windows x64 ZIP artifact on pushes. Open **Actions → Build Windows app → DualSenseWireless-Windows-x64** to download it after a successful workflow run.

## Starting the PC with a controller
A Bluetooth controller generally cannot power on a fully shut-down PC. Wake support depends on the motherboard, firmware, adapter and power state. Wake-on-LAN is a separate feature and is not equivalent to Bluetooth controller power-on.

## Disclaimer
Independent community software; not affiliated with or endorsed by Sony Interactive Entertainment, Microsoft, Nintendo, Valve or 8BitDo. Product names are trademarks of their respective owners.
