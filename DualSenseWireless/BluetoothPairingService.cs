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
    public static async Task<(bool Available, string Message)> GetAdapterStatusAsync()
    {
        try
        {
            var adapter = await BluetoothAdapter.GetDefaultAsync();
            if (adapter is null)
                return (false, "Windows meldet keinen Bluetooth-Adapter. Prüfe, ob dein PC Bluetooth-Hardware besitzt und der Adapter aktiviert ist.");
            if (!adapter.IsClassicSupported && !adapter.IsLowEnergySupported)
                return (false, "Der erkannte Bluetooth-Adapter unterstützt weder Bluetooth Classic noch Bluetooth LE.");
            return (true, "Bluetooth-Adapter erkannt. Aktive Gerätesuche wird gestartet.");
        }
        catch (Exception ex)
        {
            return (false, "Bluetooth-Adapter konnte nicht abgefragt werden: " + ex.Message);
        }
    }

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
                watcher.Updated += (_, update) =>
                {
                    if (!string.IsNullOrWhiteSpace(update.Id) && found.TryGetValue(update.Id, out var existing))
                    {
                        // Refresh pairing metadata when Windows reports a device update.
                        _ = RefreshDeviceAsync(update.Id, found);
                    }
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

    private static async Task RefreshDeviceAsync(string id, ConcurrentDictionary<string, DeviceInformation> found)
    {
        try
        {
            var refreshed = await DeviceInformation.CreateFromIdAsync(id, new[] { "System.Devices.Aep.IsPaired", "System.Devices.Aep.CanPair" }, DeviceInformationKind.AssociationEndpoint);
            if (refreshed is not null) found[id] = refreshed;
        }
        catch { /* Device may disappear while scanning. */ }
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
