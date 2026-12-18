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
    private readonly Label _status = new()
    {
        AutoSize = false,
        Dock = DockStyle.Top,
        Height = 58,
        TextAlign = ContentAlignment.MiddleLeft,
        Font = new Font("Segoe UI", 11, FontStyle.Bold),
        Text = "Status wird geprüft …"
    };

    private readonly Label _help = new()
    {
        AutoSize = false,
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 10),
        Text = "1. Bluetooth am PC einschalten.\n\n" +
               "2. Am DualSense gleichzeitig die PS-Taste und die Create-Taste " +
               "(kleine Taste links neben dem Touchpad) gedrückt halten, bis die Leuchtleiste blinkt.\n\n" +
               "3. In Windows „Bluetooth- oder anderes Gerät hinzufügen“ wählen und „Wireless Controller“ auswählen.\n\n" +
               "4. Danach den Controller in einem Spiel oder in Steam konfigurieren."
    };

    public MainForm()
    {
        Text = "PS5 DualSense – Wireless für Windows";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(520, 390);
        Size = new Size(620, 460);
        BackColor = Color.FromArgb(22, 27, 38);
        ForeColor = Color.White;

        var title = new Label
        {
            Text = "DUALSENSE WIRELESS",
            Dock = DockStyle.Top,
            Height = 48,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            ForeColor = Color.FromArgb(115, 170, 255),
            Padding = new Padding(0, 4, 0, 0)
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 58,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = BackColor,
            Padding = new Padding(0, 8, 0, 0)
        };

        var pairButton = MakeButton("Bluetooth-Einstellungen öffnen", 230);
        pairButton.Click += (_, _) => OpenBluetoothSettings();

        var refreshButton = MakeButton("Status aktualisieren", 170);
        refreshButton.Click += (_, _) => RefreshControllerStatus();

        buttons.Controls.Add(pairButton);
        buttons.Controls.Add(refreshButton);

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 8, 14, 8),
            BackColor = Color.FromArgb(30, 37, 51)
        };
        content.Controls.Add(_help);

        Controls.Add(content);
        Controls.Add(buttons);
        Controls.Add(_status);
        Controls.Add(title);

        Shown += (_, _) => RefreshControllerStatus();
    }

    private static Button MakeButton(string text, int width) => new()
    {
        Text = text,
        Width = width,
        Height = 38,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(50, 105, 190),
        ForeColor = Color.White,
        Font = new Font("Segoe UI", 9, FontStyle.Bold),
        Margin = new Padding(0, 0, 10, 0)
    };

    private static void OpenBluetoothSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("Die Bluetooth-Einstellungen konnten nicht geöffnet werden.\n" + ex.Message,
                "Fehler", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RefreshControllerStatus()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, PNPDeviceID FROM Win32_PnPEntity WHERE Present = TRUE");
            var found = false;
            var bluetooth = false;

            foreach (ManagementObject device in searcher.Get())
            {
                var name = Convert.ToString(device["Name"]) ?? "";
                var id = Convert.ToString(device["PNPDeviceID"]) ?? "";
                if (name.Contains("Wireless Controller", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("DualSense", StringComparison.OrdinalIgnoreCase))
                {
                    found = true;
                    bluetooth |= id.Contains("BTH", StringComparison.OrdinalIgnoreCase);
                }
            }

            _status.Text = found
                ? (bluetooth
                    ? "● DualSense erkannt – Bluetooth-Verbindung"
                    : "● Controller erkannt – Verbindungstyp bitte in Windows prüfen")
                : "○ Kein DualSense erkannt – bitte koppeln und erneut prüfen";
            _status.ForeColor = found ? Color.LightGreen : Color.Khaki;
        }
        catch (Exception ex)
        {
            _status.Text = "Status konnte nicht gelesen werden: " + ex.Message;
            _status.ForeColor = Color.Khaki;
        }
    }
}
