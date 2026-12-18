using System.Diagnostics;
using System.Management;
using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;
using Windows.Devices.Enumeration;

namespace DualSenseWireless;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class MainForm : Form
{
    private readonly Label _status = new();
    private readonly Label _summary = new();
    private readonly ListView _devices = new();
    private readonly ListView _bluetoothDevices = new();
    private readonly Button _refresh = new();
    private readonly Button _scanBluetooth = new();
    private readonly Button _pairSelected = new();
    private readonly TrackBar _sensitivity = new() { Minimum = 1, Maximum = 10, Value = 5, TickFrequency = 1, Width = 340 };
    private readonly TrackBar _deadzone = new() { Minimum = 0, Maximum = 30, Value = 8, TickFrequency = 5, Width = 340 };
    private readonly TrackBar _vibration = new() { Minimum = 0, Maximum = 100, Value = 70, TickFrequency = 10, Width = 340 };
    private readonly ComboBox _curve = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private readonly ComboBox _profile = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };

    private string ProfilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WirelessControllerHub", "profile.json");

    public MainForm()
    {
        Text = "Wireless Controller Hub";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(850, 700);
        Size = new Size(1080, 850);
        BackColor = Color.FromArgb(15, 19, 30);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var header = new Panel { Dock = DockStyle.Top, Height = 108, Padding = new Padding(26, 17, 24, 10), BackColor = Color.FromArgb(21, 28, 43) };
        header.Controls.Add(new Label { Text = "WIRELESS CONTROLLER HUB", Dock = DockStyle.Top, Height = 38, Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Color.FromArgb(126, 177, 255) });
        header.Controls.Add(new Label { Text = "Controller verbinden und Profile verwalten · Windows 10 / 11", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(190, 200, 218) });

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(18, 7) };
        var connectTab = new TabPage("Verbinden") { BackColor = BackColor, ForeColor = ForeColor, Padding = new Padding(20) };
        var personalizeTab = new TabPage("Personalisieren") { BackColor = BackColor, ForeColor = ForeColor, Padding = new Padding(24) };
        tabs.TabPages.Add(connectTab);
        tabs.TabPages.Add(personalizeTab);
        BuildConnectTab(connectTab);
        BuildPersonalizeTab(personalizeTab);
        Controls.Add(tabs);
        Controls.Add(header);
        LoadProfile();
        Shown += async (_, _) =>
        {
            await ScanDevicesAsync();
            await ScanBluetoothAsync();
        };
    }

    private void BuildConnectTab(TabPage page)
    {
        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, WrapContents = false };
        var settings = MakeButton("Bluetooth-Einstellungen", 190);
        settings.Click += (_, _) => OpenTarget("ms-settings:bluetooth");
        var test = MakeButton("Controller testen", 155);
        test.Click += (_, _) => OpenTarget("joy.cpl");
        _refresh.Text = "Controller aktualisieren";
        StyleButton(_refresh, 185);
        _refresh.Click += async (_, _) => await ScanDevicesAsync();
        _scanBluetooth.Text = "Bluetooth-Geräte suchen";
        StyleButton(_scanBluetooth, 185);
        _scanBluetooth.Click += async (_, _) => await ScanBluetoothAsync();
        actions.Controls.Add(settings);
        actions.Controls.Add(test);
        actions.Controls.Add(_refresh);
        actions.Controls.Add(_scanBluetooth);

        _status.Text = "Bereit";
        _status.Dock = DockStyle.Top;
        _status.Height = 36;
        _status.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        _status.ForeColor = Color.LightGreen;
        _summary.Text = "Die App nutzt Windows Bluetooth. Für die Suche muss Bluetooth eingeschaltet sein.";
        _summary.Dock = DockStyle.Top;
        _summary.Height = 42;
        _summary.ForeColor = Color.FromArgb(190, 200, 218);

        var bluetoothTitle = new Label
        {
            Text = "BLUETOOTH-GERÄTE IN REICHWEITE (KOPPLUNG)",
            Dock = DockStyle.Top,
            Height = 28,
            ForeColor = Color.FromArgb(126, 177, 255),
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Padding = new Padding(0, 5, 0, 0)
        };

        _bluetoothDevices.Dock = DockStyle.Top;
        _bluetoothDevices.Height = 165;
        ConfigureList(_bluetoothDevices);
        _bluetoothDevices.Columns.Add("Gerät", 260);
        _bluetoothDevices.Columns.Add("Status", 150);
        _bluetoothDevices.Columns.Add("Windows-Geräte-ID", 480);

        var pairingActions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false, Padding = new Padding(0, 5, 0, 0) };
        _pairSelected.Text = "Ausgewähltes Gerät koppeln";
        StyleButton(_pairSelected, 230);
        _pairSelected.Click += async (_, _) => await PairSelectedDeviceAsync();
        pairingActions.Controls.Add(_pairSelected);

        var connectedTitle = new Label
        {
            Text = "VON WINDOWS ERKANNTE CONTROLLER",
            Dock = DockStyle.Top,
            Height = 28,
            ForeColor = Color.FromArgb(126, 177, 255),
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Padding = new Padding(0, 5, 0, 0)
        };

        _devices.Dock = DockStyle.Fill;
        ConfigureList(_devices);
        _devices.Columns.Add("Controller / Gerät", 280);
        _devices.Columns.Add("Verbindung", 150);
        _devices.Columns.Add("Geräte-ID", 390);

        var help = new Label
        {
            Dock = DockStyle.Bottom, Height = 74, ForeColor = Color.FromArgb(190, 200, 218),
            Text = "Tipp: Versetze deinen Controller zuerst in den Bluetooth-Kopplungsmodus. Wähle ihn dann oben aus. Windows kann eine Bestätigung anzeigen.",
            Padding = new Padding(0, 10, 0, 0)
        };

        page.Controls.Add(_devices);
        page.Controls.Add(help);
        page.Controls.Add(connectedTitle);
        page.Controls.Add(pairingActions);
        page.Controls.Add(_bluetoothDevices);
        page.Controls.Add(bluetoothTitle);
        page.Controls.Add(_summary);
        page.Controls.Add(_status);
        page.Controls.Add(actions);
    }

    private static void ConfigureList(ListView list)
    {
        list.View = View.Details;
        list.FullRowSelect = true;
        list.GridLines = true;
        list.HideSelection = false;
        list.BackColor = Color.FromArgb(26, 34, 50);
        list.ForeColor = Color.White;
        list.BorderStyle = BorderStyle.None;
    }

    private async Task ScanBluetoothAsync()
    {
        _scanBluetooth.Enabled = false;
        _pairSelected.Enabled = false;
        _status.Text = "Suche nach Bluetooth-Geräten …";
        _status.ForeColor = Color.Khaki;

        try
        {
            var found = await BluetoothPairingService.FindUnpairedDevicesAsync();
            _bluetoothDevices.BeginUpdate();
            _bluetoothDevices.Items.Clear();

            foreach (var device in found)
            {
                var row = new ListViewItem(string.IsNullOrWhiteSpace(device.Name) ? "(Unbenanntes Gerät)" : device.Name);
                row.SubItems.Add(device.Pairing.CanPair ? "Koppelbar" : "Nicht verfügbar");
                row.SubItems.Add(device.Id);
                row.Tag = device;
                _bluetoothDevices.Items.Add(row);
            }

            _bluetoothDevices.EndUpdate();
            _status.Text = found.Count > 0
                ? $"{found.Count} noch nicht gekoppelte Bluetooth-Geräte gefunden"
                : "Keine koppelbaren Geräte gefunden";
            _status.ForeColor = found.Count > 0 ? Color.LightGreen : Color.Khaki;
            _summary.Text = found.Count > 0
                ? "Wähle ein Gerät aus und klicke auf „Ausgewähltes Gerät koppeln“. Windows führt die Kopplung aus."
                : "Controller in den Kopplungsmodus versetzen, Bluetooth prüfen und erneut suchen.";
        }
        catch (Exception ex)
        {
            _status.Text = "Bluetooth-Suche nicht möglich";
            _status.ForeColor = Color.Orange;
            _summary.Text = ex.Message + " Du kannst weiterhin die Windows-Bluetooth-Einstellungen öffnen.";
        }
        finally
        {
            _scanBluetooth.Enabled = true;
            _pairSelected.Enabled = true;
        }
    }

    private async Task PairSelectedDeviceAsync()
    {
        if (_bluetoothDevices.SelectedItems.Count == 0)
        {
            MessageBox.Show("Bitte wähle zuerst ein Bluetooth-Gerät aus der Liste aus.", "Kein Gerät ausgewählt", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_bluetoothDevices.SelectedItems[0].Tag is not DeviceInformation device)
        {
            MessageBox.Show("Die Geräteinformationen sind nicht mehr verfügbar. Bitte suche erneut.", "Gerät nicht verfügbar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _pairSelected.Enabled = false;
        _status.Text = $"Kopplung wird gestartet: {device.Name}";
        _status.ForeColor = Color.Khaki;

        try
        {
            var result = await BluetoothPairingService.PairAsync(device);
            var success = result.Status.ToString() is "Paired" or "AlreadyPaired";
            _status.Text = success ? $"Gekoppelt: {device.Name}" : $"Kopplung: {result.Status}";
            _status.ForeColor = success ? Color.LightGreen : Color.Orange;
            MessageBox.Show(
                success
                    ? $"„{device.Name}“ wurde mit Windows gekoppelt. Falls nötig, verbinde den Controller anschließend über Windows oder starte eine neue Gerätesuche."
                    : $"Windows konnte das Gerät nicht koppeln. Status: {result.Status}",
                "Bluetooth-Kopplung",
                MessageBoxButtons.OK,
                success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

            await ScanDevicesAsync();
            await ScanBluetoothAsync();
        }
        catch (Exception ex)
        {
            _status.Text = "Kopplung fehlgeschlagen";
            _status.ForeColor = Color.Orange;
            MessageBox.Show("Windows konnte das Gerät nicht koppeln.\n\n" + ex.Message, "Bluetooth-Kopplung", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _pairSelected.Enabled = true;
        }
    }

    private void BuildPersonalizeTab(TabPage page)
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        panel.Controls.Add(SectionLabel("CONTROLLER-PROFIL"));
        panel.Controls.Add(_profile);
        _profile.Items.AddRange(new object[] { "Standard", "Präzision", "Schnelle Reaktion", "Custom" });
        _profile.SelectedIndex = 0;
        panel.Controls.Add(SettingLabel("Stick-Empfindlichkeit"));
        panel.Controls.Add(_sensitivity);
        panel.Controls.Add(SettingLabel("Stick-Deadzone"));
        panel.Controls.Add(_deadzone);
        panel.Controls.Add(SettingLabel("Vibrationsstärke (Profilwert)"));
        panel.Controls.Add(_vibration);
        panel.Controls.Add(SettingLabel("Reaktionskurve"));
        _curve.Items.AddRange(new object[] { "Linear", "Sanft", "Direkt" });
        _curve.SelectedIndex = 0;
        panel.Controls.Add(_curve);
        var save = MakeButton("Profil speichern", 180);
        save.Click += (_, _) => SaveProfile();
        panel.Controls.Add(save);
        var note = new Label
        {
            AutoSize = true, MaximumSize = new Size(790, 0), Margin = new Padding(0, 18, 0, 0),
            ForeColor = Color.Khaki,
            Text = "WICHTIG: Diese Werte werden aktuell als App-Profil gespeichert. Sie verändern noch nicht die Eingabesignale in Spielen oder die Firmware des Controllers. Dafür braucht es je nach Modell eine unterstützte Schnittstelle bzw. einen passenden Treiber. Wir zeigen keine Funktion als aktiv an, die dein Controller nicht unterstützt."
        };
        panel.Controls.Add(note);
        page.Controls.Add(panel);
    }

    private static Label SectionLabel(string text) => new() { Text = text, AutoSize = true, Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Color.FromArgb(126, 177, 255), Margin = new Padding(0, 4, 0, 14) };
    private static Label SettingLabel(string text) => new() { Text = text, AutoSize = true, ForeColor = Color.White, Margin = new Padding(0, 12, 0, 2) };

    private static Button MakeButton(string text, int width)
    {
        var button = new Button { Text = text, Width = width, Height = 38, Margin = new Padding(0, 0, 12, 0) };
        StyleButton(button, width);
        return button;
    }

    private static void StyleButton(Button button, int width)
    {
        button.Width = width; button.Height = 38; button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0; button.BackColor = Color.FromArgb(49, 105, 190);
        button.ForeColor = Color.White; button.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
    }

    private static void OpenTarget(string target)
    {
        try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show("Windows konnte die Seite nicht öffnen.\n" + ex.Message, "Fehler", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private async Task ScanDevicesAsync()
    {
        _refresh.Enabled = false;
        _status.Text = "Suche nach von Windows erkannten Controllern …";
        _status.ForeColor = Color.Khaki;
        try
        {
            var found = await Task.Run(FindControllers);
            _devices.BeginUpdate();
            _devices.Items.Clear();
            foreach (var item in found)
            {
                var row = new ListViewItem(item.Name);
                row.SubItems.Add(item.Connection);
                row.SubItems.Add(item.Id);
                _devices.Items.Add(row);
            }
            _devices.EndUpdate();
            _status.Text = found.Count > 0 ? $"{found.Count} passendes Gerät von Windows erkannt" : "Noch kein Controller erkannt";
            _status.ForeColor = found.Count > 0 ? Color.LightGreen : Color.Khaki;
            _summary.Text = found.Count > 0
                ? "Windows erkennt die Geräte unten. Die Kompatibilität in Spielen hängt vom Controller und Spiel ab."
                : "Kopple zuerst einen Controller und starte danach eine neue Suche.";
        }
        catch (Exception ex)
        {
            _status.Text = "Gerätesuche fehlgeschlagen";
            _status.ForeColor = Color.Orange;
            _summary.Text = ex.Message;
        }
        finally { _refresh.Enabled = true; }
    }

    private static List<ControllerInfo> FindControllers()
    {
        var result = new List<ControllerInfo>();
        using var searcher = new ManagementObjectSearcher("SELECT Name, PNPDeviceID FROM Win32_PnPEntity WHERE Present = TRUE");
        foreach (ManagementObject device in searcher.Get())
        {
            var name = Convert.ToString(device["Name"]) ?? "";
            var id = Convert.ToString(device["PNPDeviceID"]) ?? "";
            if (!LooksLikeController(name, id)) continue;
            var bluetooth = id.Contains("BTH", StringComparison.OrdinalIgnoreCase) || id.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase);
            result.Add(new ControllerInfo(name, bluetooth ? "Bluetooth" : "Windows / USB / anderes", id));
        }
        return result.OrderBy(x => x.Name).ToList();
    }

    private static bool LooksLikeController(string name, string id)
    {
        var value = name + " " + id;
        string[] terms = { "gamepad", "game controller", "wireless controller", "dualsense", "dualshock", "xbox", "xinput", "8bitdo", "pro controller", "steam controller", "joy-con", "controller", "joystick", "hid-compliant game" };
        return terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private void SaveProfile()
    {
        try
        {
            var data = new ControllerProfile(_profile.Text, _sensitivity.Value, _deadzone.Value, _vibration.Value, _curve.Text);
            Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath)!);
            File.WriteAllText(ProfilePath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            MessageBox.Show("Profil wurde auf diesem PC gespeichert.", "Wireless Controller Hub", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show("Profil konnte nicht gespeichert werden: " + ex.Message, "Fehler", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void LoadProfile()
    {
        try
        {
            if (!File.Exists(ProfilePath)) return;
            var data = JsonSerializer.Deserialize<ControllerProfile>(File.ReadAllText(ProfilePath));
            if (data is null) return;
            _profile.SelectedItem = data.Name;
            if (_profile.SelectedIndex < 0) _profile.SelectedIndex = 3;
            _sensitivity.Value = Math.Clamp(data.Sensitivity, 1, 10);
            _deadzone.Value = Math.Clamp(data.Deadzone, 0, 30);
            _vibration.Value = Math.Clamp(data.Vibration, 0, 100);
            _curve.SelectedItem = data.Curve;
        }
        catch { /* A damaged profile must not prevent the app from starting. */ }
    }

    private sealed record ControllerInfo(string Name, string Connection, string Id);
    private sealed record ControllerProfile(string Name, int Sensitivity, int Deadzone, int Vibration, string Curve);
}
