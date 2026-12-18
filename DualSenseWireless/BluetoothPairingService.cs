using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace DualSenseWireless;

/// <summary>
/// Uses the Windows Bluetooth device-enumeration and pairing stack.
/// Windows itself presents any required confirmation UI.
/// </summary>
internal static class BluetoothPairingService
{
    public static async Task<IReadOnlyList<DeviceInformation>> FindUnpairedDevicesAsync()
    {
        var selector = BluetoothDevice.GetDeviceSelectorFromPairingState(false);
        var devices = await DeviceInformation.FindAllAsync(selector);

        return devices
            .Where(device => device.Pairing.CanPair)
            .OrderBy(device => device.Name)
            .ToList();
    }

    public static async Task<DevicePairingResult> PairAsync(DeviceInformation device)
    {
        ArgumentNullException.ThrowIfNull(device);

        if (device.Pairing.IsPaired)
            throw new InvalidOperationException("Dieses Gerät ist bereits mit Windows gekoppelt.");

        if (!device.Pairing.CanPair)
            throw new InvalidOperationException("Windows meldet, dass dieses Gerät derzeit nicht gekoppelt werden kann.");

        return await device.Pairing.PairAsync();
    }
}
