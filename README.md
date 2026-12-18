# Wireless Controller Hub for Windows

A Windows desktop companion for discovering and pairing Bluetooth controllers through the native Windows Bluetooth stack, checking Windows controller detection, and saving controller preference profiles.

## Supported platform
- Windows 10 version 2004 (build 19041) or later, and Windows 11
- Built-in Bluetooth or a compatible USB Bluetooth adapter
- .NET 8 Windows desktop runtime is included in the self-contained published build

## Bluetooth discovery and pairing
1. Turn on Bluetooth in Windows.
2. Put the controller into Bluetooth pairing mode (the button combination differs by model; follow the manufacturer's instructions).
3. Open **Wireless Controller Hub** and select **Bluetooth-Geräte suchen**.
4. Select the controller in **Bluetooth-Geräte in Reichweite** and choose **Ausgewähltes Gerät koppeln**.
5. Windows handles any required confirmation and authentication UI.
6. Select **Controller aktualisieren** to refresh the list of devices currently exposed by Windows.

The app uses `Windows.Devices.Bluetooth.BluetoothDevice.GetDeviceSelectorFromPairingState(false)` and `Windows.Devices.Enumeration.DeviceInformation.Pairing.PairAsync()`. Windows remains responsible for Bluetooth authentication and the pairing ceremony. This is native Windows pairing, not a custom Bluetooth radio implementation. If the PC has no Bluetooth hardware, software alone cannot add Bluetooth capability; a compatible adapter is required.

The discovery list currently focuses on nearby, not-yet-paired Bluetooth devices. A controller must be in pairing mode and visible to Windows to appear. Device discovery and pairing behavior can vary by controller and Bluetooth adapter.

## Controller profiles
The **Personalisieren** tab currently lets you create and save local preference profiles containing:
- Stick sensitivity preference
- Stick deadzone preference
- Vibration preference
- Response curve preference (linear, soft, direct)
- Profile name/preset

Profiles are saved under `%LOCALAPPDATA%\\WirelessControllerHub\\profile.json`.

**Current limitation:** these values are stored as preferences only. They do not yet modify the controller's raw input, vibration motor, firmware, or settings inside games. Applying them requires a supported controller-specific API or a compatible virtual-controller/input driver. Support varies by model; the app must not claim unsupported settings are applied.

## Device checks
- Uses Windows Plug-and-Play information to recognize common controller families when Windows exposes a recognizable device name (DualSense, DualShock, Xbox, 8BitDo, Switch Pro and other HID/gamepad devices).
- Shows the connection bus when Windows exposes it.
- Opens the Windows Game Controllers panel (`joy.cpl`) for testing.

## Compatibility limits
This app does not guarantee every controller works with every game. It does not install drivers, emulate XInput, or remap live controller input. Some games need Steam Input or manufacturer software. Controller and Bluetooth adapter must support compatible Bluetooth profiles.

## Build
Install the .NET 8 SDK and run in PowerShell:

```powershell
dotnet publish .\\DualSenseWireless\\DualSenseWireless.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The executable is written to:
`DualSenseWireless\\bin\\Release\\net8.0-windows10.0.19041.0\\win-x64\\publish\\DualSenseWireless.exe`

GitHub Actions also builds a Windows x64 ZIP artifact on pushes. Open **Actions → Build Windows app → DualSenseWireless-Windows-x64** to download it after the workflow completes.

## Starting the PC with a controller
A Bluetooth controller generally cannot power on a fully shut-down PC. Wake support depends on the motherboard, firmware, adapter and power state. Wake-on-LAN is a separate feature and is not equivalent to Bluetooth controller power-on.

## Disclaimer
Independent community software; not affiliated with or endorsed by Sony Interactive Entertainment, Microsoft, Nintendo, Valve or 8BitDo. Product names are trademarks of their respective owners.
