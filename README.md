# PS5 DualSense Wireless for Windows

A small Windows desktop helper for pairing a PS5 DualSense controller over Bluetooth.

## Features
- Opens the Windows Bluetooth settings.
- Shows pairing instructions for the DualSense.
- Checks whether Windows currently lists a DualSense / Wireless Controller device.
- No USB cable is needed after Bluetooth pairing.

## Requirements
- Windows 10 or Windows 11
- Bluetooth built into the PC or a Bluetooth USB adapter
- PS5 DualSense controller

## Pair the controller
1. Turn Bluetooth on in Windows.
2. Hold the **PS** button and **Create** button together until the controller light bar flashes.
3. In Windows Bluetooth settings, choose **Add device → Bluetooth → Wireless Controller**.
4. When pairing finishes, open the app and click **Status aktualisieren**.

The app uses Windows' own Bluetooth pairing flow. It does not bypass Windows pairing or install custom Bluetooth drivers.

## Build from source
Install the .NET 8 SDK, then run:

```powershell
dotnet publish .\DualSenseWireless\DualSenseWireless.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The executable is created in:
`DualSenseWireless\bin\Release\net8.0-windows\win-x64\publish\DualSenseWireless.exe`

## Download
A GitHub Actions workflow builds a Windows x64 executable whenever code is pushed to the default branch. The resulting ZIP is available under the repository's **Actions → Build Windows app → Artifacts** page.

## About starting the PC with the controller
A normal Bluetooth DualSense connection cannot reliably power on a fully shut-down PC. Wake support depends on the PC, firmware, Bluetooth adapter, and Windows power state. Wake-on-LAN is a separate network feature and is generally intended to wake a supported PC from sleep/hibernate, not to make a Bluetooth controller act as a power button.

## Disclaimer
This is an independent community utility and is not affiliated with or endorsed by Sony Interactive Entertainment. “PlayStation” and “DualSense” are trademarks of their respective owners.
