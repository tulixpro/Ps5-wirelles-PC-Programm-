using System.Diagnostics;
using System.Management;
using System.Drawing;
using System.Windows.Forms;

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
    private readonly Button _refresh = new();

    public MainForm()
    {
        Text = "Wireless Controller Hub";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(760, 560);
        Size = new Size(900, 680);
        BackColor = Color.FromArgb(15, 19, 30);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var header = new Panel { Dock = DockStyle.Top, Height = 112, Padding = new Padding(26, 18, 24, 12), BackColor = Color.FromArgb(21, 28, 43) };
        var brand = new Label { Text = "WIRELESS CONTROLLER HUB", Dock = DockStyle.Top, Height = 38, Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Color.FromArgb(126, 177, 255) };
        var subtitle = new Label { Text = "Bluetooth-Controller für Windows 10 und Windows 11 verwalten", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(190, 200, 218), Font = new Font("Segoe UI", 10) };
        header.Controls.Add(subtitle);
        header.Controls.Add(brand);

        var main = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24), BackColor = BackColor };
        var connect = MakeButton("Bluetooth-Einstellungen öffnen", 230);
        connect.Click += (_, _) => OpenTarget("ms-settings:bluetooth");
        var gamepad = MakeButton("Gamecontroller testen", 190);
        gamepad.Click += (_, _) => OpenTarget("joy.cpl");
        _refresh.Text = "Geräte suchen";
        StyleButton(_refresh, 150);
        _refresh.Click += async (_, _) => await ScanDevicesAsync();

        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
        actions.Controls.Add(connect);
        actions.Controls.Add(gamepad);
        actions.Controls.Add(_refresh);

        _status.Text = "Bereit";
        _status.Dock = DockStyle.Top;
        _status.Height = 40;
        _status.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        _status.ForeColor = Color.LightGreen;
        _summary.Text = "Erkannte Controller erscheinen hier. Zum Koppeln nutzt die App den sicheren Windows-Bluetooth-Dialog.";
        _summary.Dock = DockStyle.Top;
        _summary.Height = 48;
        _summary.ForeColor = Color.FromArgb(190, 200, 218);

        _devices.Dock = DockStyle.Fill;
        _devices.View = View.Details;
        _devices.FullRowSelect = true;
        _devices.GridLines = true;
        _devices.BackColor = Color.FromArgb(26, 34, 50);
        _devices.ForeColor = Color.White;
        _devices.BorderStyle = BorderStyle.None;
        _devices.Columns.Add("Controller / Gerät", 330);
        _devices.Columns.Add("Verbindung", 150);
        _devices.Columns.Add("Geräte-ID", 300);

        var instructions = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 132,
            ForeColor = Color.FromArgb(190, 200, 218),
            Text = "SO VERBINDEST DU EINEN CONTROLLER\n" +
                   "1. Bluetooth am PC einschalten und „Bluetooth-Einstellungen öffnen“ wählen.\n" +
                   "2. Controller in den Pairing-Modus versetzen (Tastenkombination je nach Modell unterschiedlich).\n" +
                   "3. In Windows „Gerät hinzufügen“ → „Bluetooth“ wählen und den Controller anklicken.\n" +
                   "4. Danach „Geräte suchen“ drücken. Für Eingabetests „Gamecontroller testen“ öffnen.",
            Padding = new Padding(0, 12, 0, 0)
        };

        main.Controls.Add(_devices);
        main.Controls.Add(instructions);
        main.Controls.Add(_summary);
        main.Controls.Add(_status);
        main.Controls.Add(actions);
        Controls.Add(main);
        Controls.Add(header);
        Shown += async (_, _) => await ScanDevicesAsync();
    }

    private static Button MakeButton(string text, int width)
    {
        var button = new Button { Text = text, Width = width, Height = 38, Margin = new Padding(0, 0, 12, 0) };
        StyleButton(button, width);
        return button;
    }

    private static void StyleButton(Button button, int width)
    {
        button.Width = width;
        button.Height = 38;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = Color.FromArgb(49, 105, 190);
        button.ForeColor = Color.White;
        button.Font = new Font("Segoe UI", 9, FontStyle.Bold);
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
        _status.Text = "Suche nach verbundenen Gamecontrollern …";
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
            _status.Text = found.Count > 0 ? $"{found.Count} passendes Gerät gefunden" : "Noch kein Controller erkannt";
            _status.ForeColor = found.Count > 0 ? Color.LightGreen : Color.Khaki;
            _summary.Text = found.Count > 0
                ? "Die Geräte unten werden von Windows erkannt. Die genaue Spiele-Kompatibilität hängt vom Controller und Spiel ab."
                : "Kopple zuerst einen Controller über Windows Bluetooth und starte danach eine neue Suche.";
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
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, PNPDeviceID FROM Win32_PnPEntity WHERE Present = TRUE");
        foreach (ManagementObject device in searcher.Get())
        {
            var name = Convert.ToString(device["Name"]) ?? "";
            var id = Convert.ToString(device["PNPDeviceID"]) ?? "";
            if (!LooksLikeController(name, id)) continue;
            var bluetooth = id.Contains("BTH", StringComparison.OrdinalIgnoreCase) ||
                            id.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase);
            result.Add(new ControllerInfo(name, bluetooth ? "Bluetooth" : "Windows / USB / anderes", id));
        }
        return result.OrderBy(x => x.Name).ToList();
    }

    private static bool LooksLikeController(string name, string id)
    {
        var value = name + " " + id;
        string[] terms = { "gamepad", "game controller", "wireless controller", "dualsense", "dualshock",
            "xbox", "xinput", "8bitdo", "pro controller", "steam controller", "joy-con",
            "controller", "joystick", "hid-compliant game" };
        return terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private sealed record ControllerInfo(string Name, string Connection, string Id);
}
