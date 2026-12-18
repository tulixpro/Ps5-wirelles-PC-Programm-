# Wireless Controller Hub for Windows

A Windows desktop companion for pairing and checking a wide range of Bluetooth game controllers.

## Supported platform
- Windows 10 and Windows 11
- Built-in Bluetooth or a compatible USB Bluetooth adapter

## What it does
- Opens the native Windows Bluetooth settings so users can pair controllers using Windows.
- Scans Windows Plug-and-Play devices for common game-controller names (including DualSense, DualShock, Xbox, 8BitDo, Switch Pro and other devices exposing recognizable controller/HID names).
- Shows the connection bus when Windows exposes it.
- Opens the Windows Game Controllers panel (`joy.cpl`) for testing.

## Pairing
1. Turn on Bluetooth in Windows.
2. Put your controller into its Bluetooth pairing mode. The button combination differs by controller model; consult its manufacturer instructions.
3. Open Bluetooth settings from this app.
4. Choose Add device → Bluetooth and select the controller.
5. Return to this app and choose **Geräte suchen**.

## Compatibility limits
This app does not force every controller to work with every game. It uses Windows' built-in Bluetooth pairing and device enumeration; it does not install drivers, emulate XInput, remap controls, or guarantee that a controller exposes a recognizable device name. Some games need Steam Input or the controller manufacturer's software. The controller and Bluetooth adapter must support compatible Bluetooth profiles.

## Build
Install the .NET 8 SDK and run in PowerShell:

```powershell
dotnet publish .\DualSenseWireless\DualSenseWireless.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The executable is written to:
`DualSenseWireless\bin\Release\net8.0-windows\win-x64\publish\DualSenseWireless.exe`

GitHub Actions also builds a Windows x64 ZIP artifact on pushes. Open **Actions → Build Windows app → DualSenseWireless-Windows-x64** to download it after the workflow completes.

## Starting the PC with a controller
A Bluetooth controller generally cannot power on a fully shut-down PC. Wake support depends on the motherboard, firmware, adapter and power state. Wake-on-LAN is a separate feature and is not equivalent to Bluetooth controller power-on.

## Disclaimer
Independent community software; not affiliated with or endorsed by Sony Interactive Entertainment, Microsoft, Nintendo, Valve or 8BitDo. Product names are trademarks of their respective owners.
