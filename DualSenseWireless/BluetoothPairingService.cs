using System.Collections.Concurrent;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace DualSenseWireless;

/// <summary>
/// Performs an active Windows Bluetooth discovery and uses the native Windows pairing ceremony.
/// Windows remains responsible for authentication and any system confirmation UI.
/// </summary>
internal static class BluetoothPairingService
{
    public static async Task<IReadOnlyList<DeviceInformation>> FindUnpairedDevicesAsync()
    {
        var found = new ConcurrentDictionary<string, DeviceInformation>(StringComparer.OrdinalIgnoreCase);
        var selectors = new[]
        {
            BluetoothDevice.GetDeviceSelectorFromPairingState(false),
            BluetoothLEDevice.GetDeviceSelectorFromPairingState(false)
        };
        var watchers = new List<DeviceWatcher>();

        try
        {
            foreach (var selector in selectors)
            {
                var watcher = DeviceInformation.CreateWatcher(selector);
                watcher.Added += (_, device) =>
                {
                    if (!string.IsNullOrWhiteSpace(device.Id))
                        found[device.Id] = device;
                };
                watchers.Add(watcher);
            }

            foreach (var watcher in watchers)
                watcher.Start();

            // Keep discovery active long enough for a controller in pairing mode to advertise.
            await Task.Delay(TimeSpan.FromSeconds(12));
        }
        finally
        {
            foreach (var watcher in watchers)
            {
                try
                {
                    if (watcher.Status == DeviceWatcherStatus.Started ||
                        watcher.Status == DeviceWatcherStatus.EnumerationCompleted)
                        watcher.Stop();
                }
                catch { /* Best-effort watcher cleanup. */ }
            }
        }

        return found.Values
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
