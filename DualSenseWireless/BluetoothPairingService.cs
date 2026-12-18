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
        // DualSense can be exposed through the classic Bluetooth device stack;
        // some controllers use the Bluetooth LE stack. Query both and merge by ID.
        var classicSelector = BluetoothDevice.GetDeviceSelectorFromPairingState(false);
        var leSelector = BluetoothLEDevice.GetDeviceSelectorFromPairingState(false);

        var classicTask = DeviceInformation.FindAllAsync(classicSelector).AsTask();
        var leTask = DeviceInformation.FindAllAsync(leSelector).AsTask();
        await Task.WhenAll(classicTask, leTask);

        return classicTask.Result
            .Concat(leTask.Result)
            .Where(device => device.Pairing.CanPair)
            .GroupBy(device => device.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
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
