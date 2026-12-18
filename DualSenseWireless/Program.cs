using System.Diagnostics;
using System.Management;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.Json;
using System.Windows.Forms;
using Panel = System.Windows.Forms.Panel;
using Windows.Devices.Enumeration;
using Windows.Devices.Power;

namespace DualSenseWireless;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var chooser = new StartupDeviceDialog();
        if (chooser.ShowDialog() != DialogResult.OK) return;
        Application.Run(new MainForm(chooser.SelectedMode));
    }
}

internal enum WorkspaceMode { Controller, Mouse, Keyboard }

internal sealed class StartupDeviceDialog : Form
{
    public WorkspaceMode SelectedMode { get; private set; } = WorkspaceMode.Controller;
    public StartupDeviceDialog()
    {
        Text = "Controller Hub Community Edition v1.0.0 · Workspace"; StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        ClientSize = new Size(620, 330); BackColor = Color.FromArgb(15, 19, 30); ForeColor = Color.White; Font = new Font("Segoe UI", 10);
        Controls.Add(new Label { Text = "WÄHLE DEINEN WORKSPACE", Location = new Point(28, 24), Size = new Size(560, 42), Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Color.FromArgb(126, 177, 255) });
        Controls.Add(new Label { Text = "Was möchtest du konfigurieren?", Location = new Point(30, 72), Size = new Size(540, 28), ForeColor = Color.FromArgb(190, 200, 218) });
        AddChoice("🎮  CONTROLLER", "DualSense, Gamepads und Controller-Profile", WorkspaceMode.Controller, 112);
        AddChoice("🖱  MAUS", "Zeiger- und Mausprofil-Einstellungen", WorkspaceMode.Mouse, 178);
        AddChoice("⌨  TASTATUR", "Tasten- und Tastaturprofile", WorkspaceMode.Keyboard, 244);
    }
    private void AddChoice(string title, string description, WorkspaceMode mode, int top)
    {
        var button = new Button { Text = title + "     ·     " + description, Location = new Point(28, top), Size = new Size(564, 52), TextAlign = ContentAlignment.MiddleLeft, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(29, 42, 63), ForeColor = Color.White, Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand };
        button.FlatAppearance.BorderColor = Color.FromArgb(59, 91, 137);
        button.Click += (_, _) => { SelectedMode = mode; DialogResult = DialogResult.OK; Close(); };
        Controls.Add(button);
    }
}

internal sealed class MainForm : Form
{
    private readonly Label _status = new();
    private readonly Label _summary = new();
    private readonly Label _batteryStatus = new() { AutoSize = true, ForeColor = Color.FromArgb(190, 200, 218), MaximumSize = new Size(950, 0), Padding = new Padding(0, 5, 0, 8) };
    private readonly ListView _devices = new();
    private readonly ListView _bluetoothDevices = new();
    private readonly Button _refresh = new();
    private readonly Button _scanBluetooth = new();
    private readonly Button _pairSelected = new();
    private readonly TrackBar _sensitivity = new() { Minimum = 1, Maximum = 10, Value = 5, TickFrequency = 1, Width = 340 };
    private readonly TrackBar _deadzone = new() { Minimum = 0, Maximum = 30, Value = 8, TickFrequency = 5, Width = 340 };
    private readonly TrackBar _vibration = new() { Minimum = 0, Maximum = 100, Value = 70, TickFrequency = 10, Width = 340 };
    private readonly TrackBar _aimPrecision = new() { Minimum = 0, Maximum = 100, Value = 35, TickFrequency = 10, Width = 340 };
    private readonly TrackBar _leftTriggerDeadzone = new() { Minimum = 0, Maximum = 50, Value = 5, TickFrequency = 5, Width = 340 };
    private readonly TrackBar _rightTriggerDeadzone = new() { Minimum = 0, Maximum = 50, Value = 5, TickFrequency = 5, Width = 340 };
    private readonly TrackBar _outerDeadzone = new() { Minimum = 80, Maximum = 100, Value = 100, TickFrequency = 2, Width = 340 };
    private readonly TrackBar _responseSmoothing = new() { Minimum = 0, Maximum = 100, Value = 0, TickFrequency = 10, Width = 340 };
    private readonly Label _aimPrecisionValue = new();
    private readonly TrackBar _previewInput = new() { Minimum = -100, Maximum = 100, Value = 50, TickFrequency = 25, Width = 340 };
    private readonly Label _sensitivityValue = new();
    private readonly Label _deadzoneValue = new();
    private readonly Label _vibrationValue = new();
    private readonly Label _previewOutput = new();
    private readonly ComboBox _curve = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private readonly ComboBox _profile = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private readonly ComboBox _savedProfile = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private readonly ComboBox _gameProfile = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private readonly ComboBox _mapA = MappingCombo();
    private readonly ComboBox _mapB = MappingCombo();
    private readonly ComboBox _mapX = MappingCombo();
    private readonly ComboBox _mapY = MappingCombo();
    private readonly Dictionary<string, ControllerProfile> _profiles = new(StringComparer.OrdinalIgnoreCase);
    private bool _loadingProfile;
    private readonly TrackBar _mouseSensitivity = new() { Minimum = 1, Maximum = 20, Value = 10, TickFrequency = 1, Width = 420 };
    private readonly TrackBar _mouseAcceleration = new() { Minimum = 0, Maximum = 10, Value = 0, TickFrequency = 1, Width = 420 };
    private readonly TrackBar _keyboardRepeat = new() { Minimum = 1, Maximum = 10, Value = 5, TickFrequency = 1, Width = 420 };
    private readonly TrackBar _keyboardDelay = new() { Minimum = 1, Maximum = 10, Value = 4, TickFrequency = 1, Width = 420 };
    private readonly Label _inputSettingsStatus = new();
    private WorkspaceMode _startupMode;
    private System.Windows.Forms.Timer? _fadeTimer;
    private System.Windows.Forms.Timer? _scanPulseTimer;
    private readonly ProgressBar _scanProgress = new() { Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 28, Height = 7, Dock = DockStyle.Top, Visible = false, ForeColor = Color.FromArgb(86, 155, 255) };
    private string InputSettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WirelessControllerHub", "input-settings.json");

    private string ProfilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "WirelessControllerHub", "profiles.json");

    public MainForm(WorkspaceMode startupMode)
    {
        _startupMode = startupMode;
        Text = "Controller Hub Community Edition v1.0.0";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 720);
        Size = new Size(1120, 900);
        BackColor = Color.FromArgb(15, 19, 30);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        var header = new System.Windows.Forms.Panel { Dock = DockStyle.Top, Height = 108, Padding = new Padding(26, 17, 24, 10), BackColor = Color.FromArgb(21, 28, 43) };
        header.Controls.Add(new Label { Text = "CONTROLLER HUB COMMUNITY EDITION", Dock = DockStyle.Top, Height = 42, Font = new Font("Segoe UI", 21, FontStyle.Bold), ForeColor = Color.FromArgb(126, 177, 255) });
        header.Controls.Add(new Label { Text = "VERSION 1.0.0  ·  DUALSENSE / DUALSHOCK / XBOX  ·  BLUETOOTH  ·  WINDOWS 10 / 11", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(190, 200, 218) });

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(18, 7), DrawMode = TabDrawMode.OwnerDrawFixed, ItemSize = new Size(148, 36), SizeMode = TabSizeMode.Fixed, BackColor = BackColor };
        tabs.DrawItem += (_, e) =>
        {
            var selected = e.Index == tabs.SelectedIndex;
            using var brush = new SolidBrush(selected ? Color.FromArgb(38, 58, 88) : Color.FromArgb(20, 27, 41));
            e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, new Font("Segoe UI", 9.5f, selected ? FontStyle.Bold : FontStyle.Regular),
                e.Bounds, selected ? Color.FromArgb(126, 177, 255) : Color.FromArgb(190, 200, 218),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        var connectTab = new TabPage("Verbinden") { BackColor = BackColor, ForeColor = ForeColor, Padding = new Padding(20) };
        var personalizeTab = new TabPage("Controller") { BackColor = BackColor, ForeColor = ForeColor, Padding = new Padding(24) };
        var inputTab = new TabPage("Maus & Tastatur") { BackColor = BackColor, ForeColor = ForeColor, Padding = new Padding(24) };
        var firmwareTab = new TabPage("Xbox Firmware Lab") { BackColor = BackColor, ForeColor = ForeColor, Padding = new Padding(24) };
        var studioTab = new TabPage("Controller Studio") { BackColor = BackColor, ForeColor = ForeColor, Padding = new Padding(18) };
        var creatorTab = new TabPage("3D Controller Creator") { BackColor = Color.FromArgb(10, 10, 12), ForeColor = Color.Gainsboro, Padding = new Padding(16) };
        var lightTab = new TabPage("3D & LED Studio") { BackColor = Color.FromArgb(10, 10, 12), ForeColor = Color.Gainsboro, Padding = new Padding(16) };
        var firmwareAssistantTab = new TabPage("Firmware-Assistent") { BackColor = Color.FromArgb(10, 10, 12), ForeColor = Color.Gainsboro, Padding = new Padding(16) };
        tabs.TabPages.Add(connectTab); tabs.TabPages.Add(personalizeTab); tabs.TabPages.Add(inputTab); tabs.TabPages.Add(firmwareTab); tabs.TabPages.Add(firmwareAssistantTab); tabs.TabPages.Add(studioTab); tabs.TabPages.Add(creatorTab); tabs.TabPages.Add(lightTab);
        BuildConnectTab(connectTab); BuildPersonalizeTab(personalizeTab); BuildInputTab(inputTab); BuildFirmwareLabTab(firmwareTab); BuildFirmwareAssistantTab(firmwareAssistantTab); BuildControllerStudioTab(studioTab); BuildControllerCreatorTab(creatorTab); Build3DAndLedTab(lightTab);
        Controls.Add(tabs);
        Controls.Add(header);
        LoadProfiles(); LoadInputSettings();
        tabs.SelectedIndex = _startupMode switch { WorkspaceMode.Mouse or WorkspaceMode.Keyboard => 2, _ => 0 };
        Shown += async (_, _) =>
        {
            var targetOpacity = Opacity; Opacity = 0;
            _fadeTimer = new System.Windows.Forms.Timer { Interval = 15 };
            _fadeTimer.Tick += (_, _) =>
            {
                Opacity = Math.Min(targetOpacity, Opacity + 0.08);
                if (Opacity >= targetOpacity) { _fadeTimer.Stop(); _fadeTimer.Dispose(); _fadeTimer = null; }
            };
            _fadeTimer.Start();
            await ScanDevicesAsync(); await ScanBluetoothAsync();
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
        _scanBluetooth.Text = "12-Sekunden-Bluetooth-Scan";
        StyleButton(_scanBluetooth, 185);
        _scanBluetooth.Click += async (_, _) => await ScanBluetoothAsync();
        actions.Controls.AddRange(new Control[] { settings, test, _refresh, _scanBluetooth });

        _status.Text = "Bereit";
        _status.Dock = DockStyle.Top;
        _status.Height = 36;
        _status.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        _status.ForeColor = Color.LightGreen;
        _summary.Text = "Bluetooth-Scan läuft direkt in der App. Controller vorher in den Kopplungsmodus versetzen.";
        _summary.Dock = DockStyle.Top;
        _summary.Height = 42;
        _summary.ForeColor = Color.FromArgb(190, 200, 218);
        _batteryStatus.Text = "Controller-Akku: wird geprüft …";
        _batteryStatus.Dock = DockStyle.Top;

        var bluetoothTitle = SectionLabel("BLUETOOTH-SCAN  /  KOPPLUNGSBEREITE GERÄTE");
        bluetoothTitle.Dock = DockStyle.Top;
        bluetoothTitle.Height = 30;
        _bluetoothDevices.Dock = DockStyle.Top;
        _bluetoothDevices.Height = 165;
        ConfigureList(_bluetoothDevices);
        _bluetoothDevices.Columns.Add("Gerät", 260);
        _bluetoothDevices.Columns.Add("Status", 150);
        _bluetoothDevices.Columns.Add("Windows-Geräte-ID", 480);
        _bluetoothDevices.DoubleClick += async (_, _) => await PairSelectedDeviceAsync();

        var pairingActions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false, Padding = new Padding(0, 5, 0, 0) };
        _pairSelected.Text = "Ausgewähltes Gerät koppeln";
        StyleButton(_pairSelected, 230);
        _pairSelected.Click += async (_, _) => await PairSelectedDeviceAsync();
        pairingActions.Controls.Add(_pairSelected);

        var connectedTitle = SectionLabel("ERKANNTE GAMECONTROLLER  /  WINDOWS");
        connectedTitle.Dock = DockStyle.Top;
        connectedTitle.Height = 30;
        _devices.Dock = DockStyle.Fill;
        ConfigureList(_devices);
        _devices.Columns.Add("Controller / Gerät", 280);
        _devices.Columns.Add("Familie", 130);
        _devices.Columns.Add("Verbindung", 150);
        _devices.Columns.Add("Geräte-ID", 390);

        var help = new Label
        {
            Dock = DockStyle.Bottom, Height = 112, ForeColor = Color.FromArgb(190, 200, 218),
            Text = "SO VERBINDEST DU DEINEN CONTROLLER\n1. PS5 DualSense: Create + PS gedrückt halten, bis die Leuchte blinkt.\n2. PS4 DualShock: Share + PS gedrückt halten, bis die Leuchte blinkt.\n3. Xbox: Pair-/Sync-Taste gedrückt halten.\n4. Hier „Bluetooth-Scan“ starten, Gerät auswählen und „Koppeln“ drücken. Windows kann eine Bestätigung anzeigen.",
            Padding = new Padding(0, 8, 0, 0)
        };

        page.Controls.Add(_devices);
        page.Controls.Add(help);
        page.Controls.Add(connectedTitle);
        page.Controls.Add(pairingActions);
        page.Controls.Add(_bluetoothDevices);
        page.Controls.Add(bluetoothTitle);
        page.Controls.Add(_summary);
        page.Controls.Add(_batteryStatus);
        page.Controls.Add(_scanProgress);
        page.Controls.Add(_status);
        page.Controls.Add(actions);
    }

    private void BuildPersonalizeTab(TabPage page)
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        panel.Controls.Add(SectionLabel("SPIEL-PROFIL AUSWÄHLEN"));
        _gameProfile.Items.AddRange(new object[] { "Allgemein", "Fortnite", "Rocket League", "Call of Duty", "Apex Legends", "Minecraft", "Steam-Spiel / anderes" });
        _gameProfile.SelectedIndex = 0;
        panel.Controls.Add(_gameProfile);
        panel.Controls.Add(SettingLabel("Controller-Profil für das ausgewählte Spiel"));
        panel.Controls.Add(SectionLabel("CONTROLLER-PROFIL"));
        _profile.Items.AddRange(new object[] { "Standard", "Präzision", "Schnelle Reaktion", "Custom" });
        _profile.SelectedIndex = 0;
        _profile.SelectedIndexChanged += (_, _) => { if (!_loadingProfile) ApplySelectedProfile(); };
        _gameProfile.SelectedIndexChanged += (_, _) => { if (!_loadingProfile) ApplySelectedProfile(); };
        panel.Controls.Add(_profile);
        panel.Controls.Add(SettingLabel("Gespeichertes Profil laden"));
        _savedProfile.SelectedIndexChanged += (_, _) =>
        {
            if (!_loadingProfile && _savedProfile.SelectedItem is string savedName && _profiles.TryGetValue(savedName, out var saved))
            {
                _loadingProfile = true;
                var separator = savedName.IndexOf(" · ", StringComparison.Ordinal);
                if (separator > 0)
                {
                    var gameName = savedName[..separator];
                    var gameIndex = _gameProfile.Items.IndexOf(gameName);
                    if (gameIndex >= 0) _gameProfile.SelectedIndex = gameIndex;
                    var presetName = savedName[(separator + 3)..];
                    var presetIndex = _profile.Items.IndexOf(presetName);
                    if (presetIndex >= 0) _profile.SelectedIndex = presetIndex;
                }
                _loadingProfile = false;
                ApplyProfile(saved);
            }
        };
        panel.Controls.Add(_savedProfile);

        panel.Controls.Add(SettingLabel("Stick-Empfindlichkeit"));
        panel.Controls.Add(_sensitivityValue);
        panel.Controls.Add(_sensitivity);
        panel.Controls.Add(SettingLabel("Stick-Deadzone"));
        panel.Controls.Add(_deadzoneValue);
        panel.Controls.Add(_deadzone);
        panel.Controls.Add(SettingLabel("Vibrationsstärke (Profilwert)"));
        panel.Controls.Add(_vibrationValue);
        panel.Controls.Add(_vibration);
        panel.Controls.Add(SettingLabel("Ziel-Feinsteuerung (präzisere kleine Stick-Bewegungen)"));
        panel.Controls.Add(_aimPrecisionValue);
        panel.Controls.Add(_aimPrecision);
        panel.Controls.Add(SettingLabel("Reaktionskurve"));
        _curve.Items.AddRange(new object[] { "Linear", "Sanft", "Direkt" });
        _curve.SelectedIndex = 0;
        panel.Controls.Add(_curve);

        panel.Controls.Add(SectionLabel("ERWEITERTE XBOX-PROFILWERTE"));
        panel.Controls.Add(SettingLabel("Linker Trigger: Deadzone (%)")); panel.Controls.Add(_leftTriggerDeadzone);
        panel.Controls.Add(SettingLabel("Rechter Trigger: Deadzone (%)")); panel.Controls.Add(_rightTriggerDeadzone);
        panel.Controls.Add(SettingLabel("Stick-Maximalbereich (%)")); panel.Controls.Add(_outerDeadzone);
        panel.Controls.Add(SettingLabel("Eingabe-Glättung (Profilwert)")); panel.Controls.Add(_responseSmoothing);
        panel.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(820, 0), ForeColor = Color.Khaki,
            Text = "Diese erweiterten Werte werden im lokalen Profil gespeichert und im Firmware-Simulator geprüft. Sie verändern den Xbox-Controller und Spiele noch nicht direkt." });

        _sensitivity.ValueChanged += (_, _) => UpdateTuningPreview();
        _deadzone.ValueChanged += (_, _) => UpdateTuningPreview();
        _vibration.ValueChanged += (_, _) => UpdateValueLabels();
        _aimPrecision.ValueChanged += (_, _) => UpdateTuningPreview();
        _curve.SelectedIndexChanged += (_, _) => UpdateTuningPreview();

        panel.Controls.Add(SectionLabel("STICK-KURVEN-VORSCHAU"));
        panel.Controls.Add(SettingLabel("Simulierter Stick-Eingang (kein Controller-Live-Signal)"));
        panel.Controls.Add(_previewInput);
        _previewInput.ValueChanged += (_, _) => UpdateTuningPreview();
        panel.Controls.Add(_previewOutput);

        panel.Controls.Add(SectionLabel("TASTENBELEGUNG – PROFIL VORBEREITEN"));
        panel.Controls.Add(MappingRow("Aktion A wird zu", _mapA));
        panel.Controls.Add(MappingRow("Aktion B wird zu", _mapB));
        panel.Controls.Add(MappingRow("Aktion X wird zu", _mapX));
        panel.Controls.Add(MappingRow("Aktion Y wird zu", _mapY));

        var save = MakeButton("Profil für dieses Spiel speichern", 250);
        save.Click += (_, _) => SaveProfile();
        panel.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(820, 0), ForeColor = Color.FromArgb(190, 200, 218), Text = "Spielbezogene Profile: Wähle oben ein Spiel, passe Empfindlichkeit, Deadzone, Ziel-Feinsteuerung und Kurve an und speichere das Profil. Die Feinsteuerung verändert nur die Stick-Kurve in der Vorschau. Sie erkennt keine Gegner und zieht das Fadenkreuz nicht automatisch auf Ziele. Für echte Live-Wirkung in Spielen wäre eine Controller-Eingabe-Weiterleitung nötig." });
        panel.Controls.Add(save);
        var profileActions = new FlowLayoutPanel { Width = 850, Height = 46, WrapContents = false, Margin = new Padding(0, 6, 0, 0) };
        var exportProfile = MakeButton("Profil exportieren", 175);
        exportProfile.Click += (_, _) => ExportCurrentProfile();
        var importProfile = MakeButton("Profil importieren", 175);
        importProfile.Click += (_, _) => ImportProfile();
        profileActions.Controls.Add(exportProfile);
        profileActions.Controls.Add(importProfile);
        panel.Controls.Add(profileActions);

        var note = new Label
        {
            AutoSize = true, MaximumSize = new Size(820, 0), Margin = new Padding(0, 18, 0, 0),
            ForeColor = Color.Khaki,
            Text = "TRANSPARENTER FUNKTIONSSTATUS: Empfindlichkeit, Deadzone, Ziel-Feinsteuerung und Kurve werden mathematisch in der Vorschau berechnet und in Profilen gespeichert. Die Ziel-Feinsteuerung macht kleine Stick-Bewegungen feiner; sie ist KEIN automatischer Aim-Assist und erkennt oder verfolgt keine Gegner. Die Werte werden noch nicht live in Spiele übertragen. Vibration und Tastenbelegungen sind vorerst gespeicherte Profilwerte."
        };
        panel.Controls.Add(note);
        page.Controls.Add(panel);
        UpdateValueLabels();
        UpdateTuningPreview();
    }

    private void BuildInputTab(TabPage page)
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(4) };
        panel.Controls.Add(SectionLabel("MAUS-PROFIL"));
        panel.Controls.Add(SettingLabel("Zeiger-Empfindlichkeit (Profilwert)")); panel.Controls.Add(_mouseSensitivity);
        panel.Controls.Add(SettingLabel("Beschleunigung (Profilwert)")); panel.Controls.Add(_mouseAcceleration);
        panel.Controls.Add(SectionLabel("TASTATUR-PROFIL"));
        panel.Controls.Add(SettingLabel("Tasten-Wiederholrate (Profilwert)")); panel.Controls.Add(_keyboardRepeat);
        panel.Controls.Add(SettingLabel("Wiederholverzögerung (Profilwert)")); panel.Controls.Add(_keyboardDelay);
        var save = MakeButton("Maus- & Tastaturprofil speichern", 290); save.Click += (_, _) => SaveInputSettings(); panel.Controls.Add(save);
        _inputSettingsStatus.AutoSize = true; _inputSettingsStatus.MaximumSize = new Size(820, 0);
        _inputSettingsStatus.ForeColor = Color.Khaki; _inputSettingsStatus.Margin = new Padding(0, 16, 0, 0);
        _inputSettingsStatus.Text = "Diese Werte werden als App-Profil gespeichert. Sie verändern noch nicht die Windows-weite Maus-/Tastatureingabe und werden nicht automatisch in Spiele übertragen.";
        panel.Controls.Add(_inputSettingsStatus); page.Controls.Add(panel);
    }

    private void BuildControllerStudioTab(TabPage page)
    {
        var root = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(8, 8, 10), ForeColor = Color.Gainsboro };
        var intro = new Label
        {
            Dock = DockStyle.Top, Height = 58, ForeColor = Color.FromArgb(190, 200, 218),
            Text = "CONTROLLER STUDIO · Eigene lokale Feinabstimmung für Xbox-Profile. Werte werden auf diesem PC gespeichert; sie werden nicht direkt in Xbox-Firmware oder Spiele geschrieben."
        };
        var sections = new TabControl { Dock = DockStyle.Fill, BackColor = Color.FromArgb(12, 12, 14), ForeColor = Color.Gainsboro };
        var controls = new Dictionary<string, TrackBar>(StringComparer.OrdinalIgnoreCase);
        var values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        void AddPage(string title, params (string Key, string Label, int Min, int Max, int Initial, int Tick)[] sliders)
        {
            var tab = new TabPage(title) { BackColor = Color.FromArgb(12, 12, 14), ForeColor = Color.Gainsboro, Padding = new Padding(18) };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(12, 12, 14), ForeColor = Color.Gainsboro, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
            foreach (var item in sliders)
            {
                var group = new GroupBox { Text = item.Label, BackColor = Color.FromArgb(20, 20, 23), Width = 690, Height = 88, ForeColor = Color.FromArgb(220, 220, 225), Padding = new Padding(12, 8, 12, 6), Margin = new Padding(4, 6, 4, 6) };
                var bar = new TrackBar { BackColor = Color.FromArgb(20, 20, 23), Minimum = item.Min, Maximum = item.Max, Value = item.Initial, TickFrequency = item.Tick, Width = 630, Height = 48, Tag = item.Key };
                var valueLabel = new Label { AutoSize = true, ForeColor = Color.White, Dock = DockStyle.Right, Text = item.Initial.ToString() };
                bar.ValueChanged += (_, _) => { valueLabel.Text = bar.Value.ToString(); values[item.Key] = bar.Value; };
                controls[item.Key] = bar; values[item.Key] = item.Initial;
                group.Controls.Add(bar); group.Controls.Add(valueLabel); flow.Controls.Add(group);
            }
            tab.Controls.Add(flow); sections.TabPages.Add(tab);
        }

        AddPage("Sticks",
            ("left-stick-deadzone", "Linker Stick · Deadzone (%)", 0, 30, 8, 2),
            ("right-stick-deadzone", "Rechter Stick · Deadzone (%)", 0, 30, 8, 2),
            ("left-stick-max", "Linker Stick · Maximalbereich (%)", 80, 100, 100, 2),
            ("right-stick-max", "Rechter Stick · Maximalbereich (%)", 80, 100, 100, 2),
            ("left-stick-smoothing", "Linker Stick · Glättung (%)", 0, 100, 0, 10),
            ("right-stick-smoothing", "Rechter Stick · Glättung (%)", 0, 100, 0, 10));
        AddPage("Trigger",
            ("left-trigger-deadzone", "Linker Trigger · Deadzone (%)", 0, 50, 5, 5),
            ("right-trigger-deadzone", "Rechter Trigger · Deadzone (%)", 0, 50, 5, 5),
            ("left-trigger-sensitivity", "Linker Trigger · Empfindlichkeit", 1, 10, 5, 1),
            ("right-trigger-sensitivity", "Rechter Trigger · Empfindlichkeit", 1, 10, 5, 1));
        AddPage("Vibration",
            ("vibration-left", "Linker Vibrationsmotor · Profilwert (%)", 0, 100, 70, 10),
            ("vibration-right", "Rechter Vibrationsmotor · Profilwert (%)", 0, 100, 70, 10),
            ("vibration-trigger", "Trigger-Effekt · Profilwert (%)", 0, 100, 0, 10));
        AddPage("Weitere",
            ("gyro-sensitivity", "Bewegungssteuerung · Profilwert", 0, 100, 50, 10),
            ("stick-response", "Stick-Reaktionskurve · Profilwert", 0, 100, 50, 10),
            ("button-repeat", "Wiederholrate · Profilwert", 1, 20, 5, 1));

        var energySave = new CheckBox
        {
            Text = "Energiespar-Profil aktivieren (lokales Profil)",
            AutoSize = true, ForeColor = Color.LightGreen, Padding = new Padding(4, 8, 4, 4),
            Checked = false
        };
        var energyHint = new Label
        {
            AutoSize = true, MaximumSize = new Size(850, 0),
            ForeColor = Color.FromArgb(170, 185, 205),
            Text = "Reduziert in diesem lokalen Profil die empfohlenen Vibrations- und Bewegungswerte. Eine echte Änderung des Controller-Stromverbrauchs ist nur möglich, wenn das jeweilige Gerät eine unterstützte Steuerungsschnittstelle bereitstellt."
        };
        var status = new Label { AutoSize = true, ForeColor = Color.FromArgb(190, 200, 218), Padding = new Padding(10, 10, 0, 0), Text = "Noch nicht gespeichert." };
        energySave.CheckedChanged += (_, _) =>
        {
            values["energy-saving-enabled"] = energySave.Checked ? 1 : 0;
            if (energySave.Checked)
            {
                foreach (var key in new[] { "vibration-left", "vibration-right" })
                    if (controls.TryGetValue(key, out var bar)) bar.Value = Math.Min(bar.Value, 30);
                if (controls.TryGetValue("vibration-trigger", out var triggerBar)) triggerBar.Value = 0;
                if (controls.TryGetValue("gyro-sensitivity", out var gyroBar)) gyroBar.Value = 0;
            }
            status.Text = energySave.Checked
                ? "Energiespar-Profil ausgewählt – bitte speichern."
                : "Energiespar-Profil ausgeschaltet – bitte speichern.";
        };
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, BackColor = Color.FromArgb(8, 8, 10), Height = 54, Padding = new Padding(0, 8, 0, 0), WrapContents = false };
        var save = MakeButton("Studio-Profil speichern", 210);
        var reset = MakeButton("Studio zurücksetzen", 190);
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WirelessControllerHub", "controller-studio.json");
        try
        {
            if (File.Exists(path))
            {
                var loaded = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(path));
                if (loaded is not null)
                    foreach (var entry in loaded)
                        if (controls.TryGetValue(entry.Key, out var bar)) bar.Value = Math.Clamp(entry.Value, bar.Minimum, bar.Maximum);
                        else if (entry.Key == "energy-saving-enabled") energySave.Checked = entry.Value == 1;
            }
        }
        catch { status.Text = "Gespeicherte Studio-Werte konnten nicht geladen werden; Standardwerte aktiv."; }
        save.Click += (_, _) =>
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, JsonSerializer.Serialize(values, new JsonSerializerOptions { WriteIndented = true }));
                status.Text = "Studio-Profil lokal gespeichert.";
                status.ForeColor = Color.LightGreen;
            }
            catch (Exception ex) { status.Text = "Speichern fehlgeschlagen: " + ex.Message; status.ForeColor = Color.Orange; }
        };
        reset.Click += (_, _) =>
        {
            energySave.Checked = false;
            foreach (var bar in controls.Values) bar.Value = bar.Tag?.ToString() switch
            {
                "left-stick-deadzone" or "right-stick-deadzone" => 8,
                "left-stick-max" or "right-stick-max" => 100,
                "left-stick-smoothing" or "right-stick-smoothing" => 0,
                "left-trigger-deadzone" or "right-trigger-deadzone" => 5,
                "left-trigger-sensitivity" or "right-trigger-sensitivity" => 5,
                "vibration-left" or "vibration-right" => 70,
                "vibration-trigger" => 0,
                "gyro-sensitivity" or "stick-response" => 50,
                "button-repeat" => 5,
                _ => bar.Minimum
            };
            status.Text = "Standardwerte wiederhergestellt – noch nicht gespeichert.";
            status.ForeColor = Color.FromArgb(190, 200, 218);
        };
        footer.Controls.Add(save); footer.Controls.Add(reset); footer.Controls.Add(status);
        var energyPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 76, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        energyPanel.Controls.Add(energySave); energyPanel.Controls.Add(energyHint);
        root.Controls.Add(sections); root.Controls.Add(footer); root.Controls.Add(energyPanel); root.Controls.Add(intro);
        page.Controls.Add(root);
    }

    private void BuildControllerCreatorTab(TabPage page)
    {
        var root = new Panel { Dock = DockStyle.Fill };
        var heading = new Label { Dock = DockStyle.Top, Height = 48, Text = "3D CONTROLLER CREATOR  ·  Baue deinen virtuellen Controller", Font = new Font("Segoe UI", 15, FontStyle.Bold), ForeColor = Color.FromArgb(126, 177, 255) };
        var stage = new Panel { Dock = DockStyle.Top, Height = 390, BackColor = Color.FromArgb(10, 14, 24), BorderStyle = BorderStyle.FixedSingle };
        var tools = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false, Padding = new Padding(0, 5, 0, 0) };
        var explode = MakeButton("Bauteile auseinandernehmen", 230);
        var assemble = MakeButton("Zusammenbauen", 155);
        var create = MakeButton("Neuer Entwurf", 140);
        tools.Controls.AddRange(new Control[] { explode, assemble, create });
        var lower = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        var selectedTitle = new Label { Dock = DockStyle.Top, Height = 30, Text = "Bauteil auswählen", ForeColor = Color.FromArgb(126, 177, 255), Font = new Font("Segoe UI", 12, FontStyle.Bold) };
        var description = new Label { Dock = DockStyle.Top, Height = 34, Text = "Klicke im Modell auf Gehäuse, Sticks, D-Pad, Tasten, Trigger oder Akku.", ForeColor = Color.FromArgb(190, 200, 218) };
        var options = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 82, WrapContents = false };
        var color = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
        color.Items.AddRange(new object[] { "Mitternacht", "Graphit", "Weiß", "Rot", "Blau", "Violett", "Mint" }); color.SelectedIndex = 0;
        var finish = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
        finish.Items.AddRange(new object[] { "Matt", "Glänzend", "Metallisch" }); finish.SelectedIndex = 0;
        var detail = new TrackBar { Minimum = 0, Maximum = 100, Value = 50, TickFrequency = 10, Width = 220 };
        options.Controls.Add(new Label { Text = "Farbe", AutoSize = true, ForeColor = Color.White, Padding = new Padding(0, 9, 0, 0) });
        options.Controls.Add(color); options.Controls.Add(new Label { Text = "Oberfläche", AutoSize = true, ForeColor = Color.White, Padding = new Padding(10, 9, 0, 0) });
        options.Controls.Add(finish); options.Controls.Add(new Label { Text = "Detailgrad", AutoSize = true, ForeColor = Color.White, Padding = new Padding(10, 9, 0, 0) }); options.Controls.Add(detail);
        var saveRow = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, WrapContents = false };
        var name = new TextBox { Width = 230, Text = "Mein Controller", Font = new Font("Segoe UI", 10) };
        var save = MakeButton("Entwurf kostenlos speichern", 225);
        var status = new Label { AutoSize = true, ForeColor = Color.FromArgb(190, 200, 218), Padding = new Padding(10, 10, 0, 0), Text = "Noch kein Entwurf gespeichert." };
        saveRow.Controls.AddRange(new Control[] { name, save, status });
        lower.Controls.Add(options); lower.Controls.Add(description); lower.Controls.Add(selectedTitle);
        var selectedPart = "Gehäuse";
        var explodeAmount = 0f;
        var partHits = new Dictionary<string, Rectangle>();
        Color shellColor = Color.FromArgb(65, 92, 130);
        var partColors = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);
        var partColorNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var animation = new System.Windows.Forms.Timer { Interval = 16 };
        animation.Tick += (_, _) =>
        {
            explodeAmount = Math.Min(1f, explodeAmount + 0.045f);
            stage.Invalidate();
            if (explodeAmount >= 1f) animation.Stop();
        };
        void BeginExplode() { animation.Stop(); explodeAmount = 0; animation.Start(); }
        void DrawPart(Graphics g, string key, Rectangle bounds, Color baseColor, int dx, int dy, bool round = false)
        {
            var r = new Rectangle(bounds.X + dx, bounds.Y + dy, bounds.Width, bounds.Height);
            partHits[key] = r;
            var renderedColor = partColors.TryGetValue(key, out var customColor) ? customColor : baseColor;
            using var brush = new LinearGradientBrush(r, ControlPaint.Light(renderedColor, 0.28f), ControlPaint.Dark(renderedColor, 0.25f), 55f);
            using var pen = new Pen(selectedPart == key ? Color.FromArgb(255, 204, 92) : Color.FromArgb(125, 160, 205), selectedPart == key ? 3f : 1.4f);
            if (round) { g.FillEllipse(brush, r); g.DrawEllipse(pen, r); }
            else { using var path = CreateRoundedRectangle(r, 18); g.FillPath(brush, path); g.DrawPath(pen, path); }
            using var font = new Font("Segoe UI", 8, FontStyle.Bold);
            var labelRect = new Rectangle(r.X - 12, r.Bottom + 2, r.Width + 24, 18);
            g.DrawString(key, font, Brushes.Gainsboro, labelRect, new StringFormat { Alignment = StringAlignment.Center });
        }
        stage.Paint += (_, e) =>
        {
            var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(stage.BackColor); partHits.Clear();
            using var titleFont = new Font("Segoe UI", 9, FontStyle.Bold);
            g.DrawString(explodeAmount > 0.05f ? "EXPLODED VIEW  ·  Bauteile anklicken" : "3D-ANSICHT  ·  Bauteile anklicken", titleFont, Brushes.LightSteelBlue, 18, 12);
            var cx = stage.ClientSize.Width / 2; var cy = 160;
            using (var shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(shadow, cx - 250, cy + 112, 500, 48);
            int spread = (int)(explodeAmount * 76);
            // 3D-style layered controller assembly, rendered locally without external model assets.
            DrawPart(g, "Gehäuse", new Rectangle(cx - 220, cy - 55, 440, 145), shellColor, 0, 0);
            DrawPart(g, "Akku", new Rectangle(cx - 55, cy + 8, 110, 42), Color.FromArgb(72, 82, 98), 0, spread);
            DrawPart(g, "Linker Stick", new Rectangle(cx - 132, cy - 22, 52, 52), Color.FromArgb(90, 105, 125), -spread, -spread, true);
            DrawPart(g, "Rechter Stick", new Rectangle(cx + 80, cy - 22, 52, 52), Color.FromArgb(90, 105, 125), spread, -spread, true);
            DrawPart(g, "D-Pad", new Rectangle(cx - 185, cy + 2, 52, 48), Color.FromArgb(42, 48, 60), -spread, spread);
            DrawPart(g, "Aktionstasten", new Rectangle(cx + 135, cy + 2, 62, 48), Color.FromArgb(44, 80, 145), spread, spread);
            DrawPart(g, "Trigger", new Rectangle(cx - 170, cy - 78, 105, 24), Color.FromArgb(76, 89, 110), -spread, -spread);
            DrawPart(g, "Schultertasten", new Rectangle(cx + 65, cy - 78, 105, 24), Color.FromArgb(76, 89, 110), spread, -spread);
            using var small = new Font("Segoe UI", 8);
            g.DrawString("Ansicht ist ein interaktives 3D-Stil-Konzeptmodell – kein maßstabsgetreues CAD-Modell.", small, Brushes.Gray, 18, stage.Height - 24);
        };
        stage.MouseClick += (_, e) =>
        {
            foreach (var hit in partHits.Reverse())
                if (hit.Value.Contains(e.Location))
                {
                    selectedPart = hit.Key; selectedTitle.Text = "Ausgewählt: " + selectedPart;
                    description.Text = "Passe das Erscheinungsbild dieses Bauteils an. Die Auswahl wird im Entwurf gespeichert.";
                    stage.Invalidate(); break;
                }
        };
        color.SelectedIndexChanged += (_, _) =>
        {
            shellColor = color.Text switch
            {
                "Graphit" => Color.FromArgb(58, 64, 76), "Weiß" => Color.FromArgb(195, 205, 218),
                "Rot" => Color.FromArgb(150, 45, 55), "Blau" => Color.FromArgb(42, 86, 155),
                "Violett" => Color.FromArgb(100, 65, 145), "Mint" => Color.FromArgb(70, 140, 125),
                _ => Color.FromArgb(65, 92, 130)
            };
            partColors[selectedPart] = shellColor;
            partColorNames[selectedPart] = color.Text;
            stage.Invalidate();
        };
        explode.Click += (_, _) => BeginExplode();
        assemble.Click += (_, _) => { animation.Stop(); explodeAmount = 0; stage.Invalidate(); };
        create.Click += (_, _) =>
        {
            name.Text = "Mein Controller " + DateTime.Now.ToString("HHmm");
            selectedPart = "Gehäuse"; color.SelectedIndex = 0; finish.SelectedIndex = 0; detail.Value = 50;
            selectedTitle.Text = "Bauteil auswählen"; explodeAmount = 0; stage.Invalidate();
            status.Text = "Neuer Entwurf bereit.";
        };
        var savePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WirelessControllerHub", "controller-designs.json");
        save.Click += (_, _) =>
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
                var designs = File.Exists(savePath) ? JsonSerializer.Deserialize<List<ControllerDesign>>(File.ReadAllText(savePath)) ?? new() : new();
                designs.RemoveAll(x => string.Equals(x.Name, name.Text.Trim(), StringComparison.OrdinalIgnoreCase));
                designs.Add(new ControllerDesign(string.IsNullOrWhiteSpace(name.Text) ? "Mein Controller" : name.Text.Trim(), color.Text, finish.Text, detail.Value, new Dictionary<string, string>(partColorNames), DateTimeOffset.Now));
                File.WriteAllText(savePath, JsonSerializer.Serialize(designs, new JsonSerializerOptions { WriteIndented = true }));
                status.Text = "Entwurf lokal gespeichert · " + designs.Count + " Design(s)."; status.ForeColor = Color.LightGreen;
            }
            catch (Exception ex) { status.Text = "Speichern fehlgeschlagen: " + ex.Message; status.ForeColor = Color.Orange; }
        };
        root.Controls.Add(lower); root.Controls.Add(stage); root.Controls.Add(tools); root.Controls.Add(heading); root.Controls.Add(saveRow);
        page.Controls.Add(root);
        stage.Invalidate();
    }

    private void Build3DAndLedTab(TabPage page)
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(8, 8, 10), Padding = new Padding(12) };
        var title = new Label { Dock = DockStyle.Top, Height = 42, Text = "3D CONTROLLER & LIGHTBAR STUDIO", Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Color.Gainsboro };
        var info = new Label { Dock = DockStyle.Bottom, Height = 48, ForeColor = Color.Khaki, Text = "LED-Vorschau und 3D-Modell: Einstellungen werden lokal gespeichert. Die LED-Farbe wird noch nicht an den Controller übertragen." };
        var controls = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 285, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(12), BackColor = Color.FromArgb(16, 16, 19) };
        var stage = new Controller3DPreview { Dock = DockStyle.Fill, BackColor = Color.FromArgb(12, 12, 15), LedColor = Color.DeepSkyBlue };
        var model = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
        model.Items.AddRange(new object[] { "PS5 DualSense", "PS4 DualShock 4", "Xbox Controller", "Switch Pro Controller" }); model.SelectedIndex = 0;
        var ledColor = Color.DeepSkyBlue;
        var colorPresets = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
        colorPresets.Items.AddRange(new object[] { "Cyan", "Violett", "Blau", "Rot", "Grün", "Orange", "Weiß" });
        colorPresets.SelectedIndex = 0;
        colorPresets.SelectedIndexChanged += (_, _) =>
        {
            if (colorPresets.SelectedIndex < 0) return;
            ledColor = colorPresets.Text switch
            {
                "Violett" => Color.MediumPurple, "Blau" => Color.RoyalBlue, "Rot" => Color.IndianRed,
                "Grün" => Color.LimeGreen, "Orange" => Color.DarkOrange, "Weiß" => Color.White,
                _ => Color.DeepSkyBlue
            };
            stage.LedColor = ledColor; stage.Invalidate();
        };
        var colorButton = MakeButton("Eigene LED-Farbe wählen", 245);
        colorButton.Click += (_, _) =>
        {
            using var dialog = new ColorDialog { Color = ledColor, FullOpen = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) { ledColor = dialog.Color; stage.LedColor = ledColor; colorPresets.SelectedIndex = -1; stage.Invalidate(); }
        };
        var brightness = new TrackBar { Minimum = 0, Maximum = 100, Value = 80, TickFrequency = 10, Width = 245 };
        var brightnessLabel = SettingLabel("LED-Helligkeit: 80%");
        var baseBrightness = brightness.Value / 100f;
        brightness.ValueChanged += (_, _) => { brightnessLabel.Text = $"LED-Helligkeit: {brightness.Value}%"; baseBrightness = brightness.Value / 100f; stage.Brightness = baseBrightness; stage.Invalidate(); };
        var effect = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 245 };
        effect.Items.AddRange(new object[] { "Dauerlicht", "Atmen (Vorschau)", "Farbwechsel (Vorschau)", "LED aus" }); effect.SelectedIndex = 0;
        var animationPhase = 0f;
        var ledAnimation = new System.Windows.Forms.Timer { Interval = 60 };
        ledAnimation.Tick += (_, _) =>
        {
            if (effect.Text == "Atmen (Vorschau)")
            {
                animationPhase += .07f;
                stage.Brightness = baseBrightness * (.18f + .82f * (0.5f + 0.5f * MathF.Sin(animationPhase)));
                stage.Invalidate();
            }
            else if (effect.Text == "Farbwechsel (Vorschau)")
            {
                animationPhase += .025f;
                var hue = (animationPhase * 57f) % 360f;
                stage.LedColor = ColorFromHue(hue);
                stage.Brightness = baseBrightness;
                stage.Invalidate();
            }
        };
        ledAnimation.Start();
        page.Disposed += (_, _) => ledAnimation.Dispose();
        var explode = MakeButton("3D-Teile auseinanderziehen", 245);
        var assemble = MakeButton("Modell zusammenbauen", 245);
        var reset = MakeButton("3D-Ansicht zurücksetzen", 245);
        explode.Click += (_, _) => { stage.Exploded = true; stage.Invalidate(); };
        assemble.Click += (_, _) => { stage.Exploded = false; stage.Invalidate(); };
        reset.Click += (_, _) => { stage.ResetView(); stage.Invalidate(); };
        model.SelectedIndexChanged += (_, _) => { stage.ModelName = model.Text; stage.Invalidate(); };
        effect.SelectedIndexChanged += (_, _) => { stage.Effect = effect.Text; animationPhase = 0; stage.Brightness = baseBrightness; stage.Invalidate(); };
        var save = MakeButton("LED-Profil lokal speichern", 245);
        var status = new Label { AutoSize = true, MaximumSize = new Size(245, 0), ForeColor = Color.LightGreen, Text = "Vorschau bereit." };
        var profilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WirelessControllerHub", "led-preview.json");
        save.Click += (_, _) =>
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(profilePath)!);
                var data = new LedPreviewProfile(model.Text, ColorTranslator.ToHtml(ledColor), brightness.Value, effect.Text, DateTimeOffset.Now);
                File.WriteAllText(profilePath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
                status.Text = "LED-Profil lokal gespeichert."; status.ForeColor = Color.LightGreen;
            }
            catch (Exception ex) { status.Text = "Speichern fehlgeschlagen: " + ex.Message; status.ForeColor = Color.Orange; }
        };
        controls.Controls.Add(SectionLabel("CONTROLLER-MODELL")); controls.Controls.Add(model);
        controls.Controls.Add(SectionLabel("LIGHTBAR / LED")); controls.Controls.Add(colorPresets); controls.Controls.Add(colorButton); controls.Controls.Add(brightnessLabel); controls.Controls.Add(brightness);
        controls.Controls.Add(SettingLabel("Lichteffekt")); controls.Controls.Add(effect);
        controls.Controls.Add(SectionLabel("3D-ANSICHT")); controls.Controls.Add(explode); controls.Controls.Add(assemble); controls.Controls.Add(reset);
        controls.Controls.Add(save); controls.Controls.Add(status);
        root.Controls.Add(stage); root.Controls.Add(controls); root.Controls.Add(info); root.Controls.Add(title);
        page.Controls.Add(root);
        try
        {
            if (File.Exists(profilePath))
            {
                var saved = JsonSerializer.Deserialize<LedPreviewProfile>(File.ReadAllText(profilePath));
                if (saved is not null)
                {
                    var modelIndex = model.Items.IndexOf(saved.Model);
                    if (modelIndex >= 0) model.SelectedIndex = modelIndex;
                    var restored = ColorTranslator.FromHtml(saved.Color);
                    ledColor = restored; stage.LedColor = restored;
                    brightness.Value = Math.Clamp(saved.Brightness, brightness.Minimum, brightness.Maximum);
                    var effectIndex = effect.Items.IndexOf(saved.Effect);
                    if (effectIndex >= 0) effect.SelectedIndex = effectIndex;
                    status.Text = "Letztes LED-Profil geladen."; status.ForeColor = Color.LightGreen;
                }
            }
        }
        catch { status.Text = "Gespeichertes LED-Profil konnte nicht geladen werden."; status.ForeColor = Color.Khaki; }
    }

    private void BuildFirmwareAssistantTab(TabPage page)
    {
        var root = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(8, 8, 10), AutoScroll = true, Padding = new Padding(8) };
        var heading = new Label
        {
            Dock = DockStyle.Top, Height = 54, ForeColor = Color.White,
            Font = new Font("Segoe UI", 17, FontStyle.Bold),
            Text = "SICHERER FIRMWARE-UPDATE-ASSISTENT"
        };
        var intro = new Label
        {
            Dock = DockStyle.Top, Height = 66, ForeColor = Color.FromArgb(190, 200, 218),
            Text = "Wähle dein Controller-Modell. Die App öffnet den offiziellen Update-Weg des Herstellers und erklärt dir, was zu tun ist. Sie lädt keine fremde Firmware und schreibt nicht selbst in den Controller."
        };
        var content = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoScroll = true, BackColor = Color.FromArgb(8, 8, 10), Padding = new Padding(4)
        };
        var modelLabel = SectionLabel("CONTROLLER-MODELL");
        var model = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, Width = 390, BackColor = Color.FromArgb(25, 25, 29),
            ForeColor = Color.White, Font = new Font("Segoe UI", 10)
        };
        model.Items.AddRange(new object[] { "PS5 DualSense / DualSense Edge", "PS4 DualShock 4", "Xbox Wireless Controller", "Nintendo Switch Pro Controller", "Anderes / nicht sicher" });
        model.SelectedIndex = 0;
        var details = new Label
        {
            AutoSize = true, MaximumSize = new Size(900, 0), ForeColor = Color.FromArgb(210, 215, 225),
            Padding = new Padding(0, 10, 0, 10)
        };
        var open = MakeButton("Offiziellen Update-Weg öffnen", 280);
        var scan = MakeButton("Windows-Controllerliste prüfen", 280);
        var scanResult = new Label
        {
            AutoSize = true, MaximumSize = new Size(900, 0), ForeColor = Color.Khaki,
            Text = "Noch keine Geräteprüfung ausgeführt."
        };
        string target = "https://www.playstation.com/de-de/support/hardware/accessories/";
        void UpdateDetails()
        {
            switch (model.SelectedIndex)
            {
                case 0:
                    details.Text = "DUALSENSE / EDGE\nSony bestätigt: DualSense und DualSense Edge lassen sich am Windows-PC mit der offiziellen PlayStation Accessories-App aktualisieren. Auf der Sony-Supportseite findest du den offiziellen Download. Verbinde den Controller nach Möglichkeit per USB und folge den Anweisungen der App. Die App zeigt selbst an, ob ein Update verfügbar ist; diese Drittanbieter-App liest keine Sony-Firmwareversion aus.";
                    target = "https://controller.dl.playstation.net/controller/lang/de/fwupdater.html";
                    break;
                case 1:
                    details.Text = "DUALSHOCK 4\nSony führt den DualShock 4 nicht in der offiziellen Windows-PlayStation-Accessories-App als unterstütztes Firmware-Update-Modell auf. Diese App bietet daher keinen PC-Flash-Vorgang dafür an. Verwende nur offizielle PlayStation-Hilfe und keine zufälligen Firmware-Dateien.";
                    target = "https://www.playstation.com/de-de/support/hardware/";
                    break;
                case 2:
                    details.Text = "XBOX WIRELESS CONTROLLER\nVerwende die offizielle Xbox Accessories-App aus dem Microsoft Store. Verbinde den Controller nach Möglichkeit per USB und prüfe dort, ob ein Firmware-Update angeboten wird. Folge den Anweisungen der App; trenne das Kabel während eines laufenden Updates nicht.";
                    target = "ms-windows-store://pdp/?ProductId=9NBLGGH30XJ3";
                    break;
                case 3:
                    details.Text = "NINTENDO SWITCH PRO CONTROLLER\nDas Controller-Update wird über die Nintendo Switch-Konsole durchgeführt, nicht über einen Windows-PC. Auf der Konsole: Systemeinstellungen → Controller und Sensoren → Controller aktualisieren. Verbinde den Controller mit der Konsole und folge den Bildschirmanweisungen.";
                    target = "https://www.nintendo.com/de-de/Support/Fehlersuche/Aktualisieren-der-Controller-Firmware-auf-Nintendo-Switch-1294569.html";
                    break;
                default:
                    details.Text = "UNBEKANNTES MODELL\nBitte prüfe zuerst Hersteller und genaue Modellbezeichnung auf der Rückseite oder in Windows. Installiere keine Firmware, die nicht ausdrücklich für genau dieses Modell vorgesehen ist.";
                    target = "https://support.microsoft.com/de-de";
                    break;
            }
        }
        model.SelectedIndexChanged += (_, _) => UpdateDetails();
        open.Click += (_, _) => OpenTarget(target);
        scan.Click += async (_, _) =>
        {
            await ScanDevicesAsync();
            var found = _devices.Items.Cast<ListViewItem>()
                .Where(item => item.SubItems.Count > 1)
                .Select(item => item.Text + " (" + item.SubItems[1].Text + ")")
                .ToArray();
            scanResult.Text = found.Length > 0
                ? "Windows-Geräteübersicht: " + string.Join(" · ", found) + "\nHinweis: Die Geräteerkennung bestätigt nicht, dass eine bestimmte Firmware-Version verfügbar ist."
                : "Windows meldet aktuell keinen erkannten Controller. Verbinde ihn per USB/Bluetooth und aktualisiere die Geräteliste.";
            scanResult.ForeColor = found.Length > 0 ? Color.LightGreen : Color.Khaki;
        };
        content.Controls.Add(modelLabel);
        content.Controls.Add(model);
        content.Controls.Add(details);
        content.Controls.Add(open);
        content.Controls.Add(scan);
        content.Controls.Add(scanResult);
        content.Controls.Add(new Label
        {
            AutoSize = true, MaximumSize = new Size(900, 0), ForeColor = Color.Khaki,
            Padding = new Padding(0, 14, 0, 0),
            Text = "WICHTIG: Firmware ist modell- und hardwareabhängig. Ein falsches Paket kann den Controller beschädigen. Der Assistent führt selbst keinen Flash-Vorgang aus und zeigt keine erfundenen Versionsnummern an."
        });
        root.Controls.Add(content);
        root.Controls.Add(intro);
        root.Controls.Add(heading);
        page.Controls.Add(root);
        UpdateDetails();
    }

    private void BuildFirmwareLabTab(TabPage page)
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(4) };
        panel.Controls.Add(SectionLabel("XBOX FIRMWARE LAB · SICHERER ENTWICKLUNGSMODUS"));
        panel.Controls.Add(new Label
        {
            AutoSize = true, MaximumSize = new Size(850, 0), ForeColor = Color.FromArgb(190, 200, 218),
            Text = "Diese erste Version ist ein lokaler Firmware-Protokoll-Simulator. Handelsübliche Xbox-Controller bieten keinen allgemein unterstützten Weg, beliebige Drittanbieter-Firmware über USB oder Bluetooth zu installieren. Daher werden keine Controller-Firmware geschrieben und keine Bootloader angesprochen."
        });

        var hardwareStatus = new Label { AutoSize = true, MaximumSize = new Size(850, 0), ForeColor = Color.Khaki, Margin = new Padding(0, 12, 0, 8), Text = "Xbox-Gerätestatus: Noch nicht aktualisiert. Verbinde den Controller per USB oder Bluetooth und aktualisiere die Geräteliste." };
        var batteryStatus = new Label { AutoSize = true, MaximumSize = new Size(850, 0), ForeColor = Color.Khaki, Text = "Controller-Akku: Noch nicht abgefragt. Windows stellt den Akkustand dieses Xbox-Modells möglicherweise nicht über eine öffentliche Geräte-Schnittstelle bereit." };
        var refresh = MakeButton("Xbox-Gerätestatus aktualisieren", 270);
        refresh.Click += async (_, _) =>
        {
            await ScanDevicesAsync();
            var xboxCount = _devices.Items.Cast<ListViewItem>().Count(item => item.SubItems.Count > 1 && item.SubItems[1].Text.Equals("Xbox", StringComparison.OrdinalIgnoreCase));
            hardwareStatus.Text = xboxCount > 0
                ? $"Xbox-Gerätestatus: Windows meldet {xboxCount} Xbox-Gerät(e). Verbindung über USB oder Bluetooth; Firmware-Schreibzugriff ist nicht verfügbar."
                : "Xbox-Gerätestatus: Kein Xbox-Controller in der Windows-Geräteliste erkannt. Prüfe USB-Kabel, Bluetooth-Kopplung und Windows Gamecontroller.";
            hardwareStatus.ForeColor = xboxCount > 0 ? Color.LightGreen : Color.Khaki;
            batteryStatus.Text = xboxCount > 0
                ? "Controller-Akku: Windows-Gerät erkannt, aber kein verlässlicher Prozentwert über die aktuell verwendete Windows-Geräteinventarisierung verfügbar. Es wird kein PC-Akkuwert als Controller-Akku ausgegeben."
                : "Controller-Akku: Nicht verfügbar – zuerst einen Xbox-Controller verbinden.";
            batteryStatus.ForeColor = Color.Khaki;
        };
        panel.Controls.Add(hardwareStatus);
        panel.Controls.Add(batteryStatus);
        panel.Controls.Add(refresh);

        panel.Controls.Add(SectionLabel("SIMULIERTE FIRMWARE-KONFIGURATION"));
        panel.Controls.Add(new Label { AutoSize = true, ForeColor = Color.White, Text = "Stick-Deadzone und Empfindlichkeit aus dem aktuellen Controller-Profil werden in ein versioniertes Testpaket serialisiert." });
        var testResult = new Label { AutoSize = true, MaximumSize = new Size(850, 0), ForeColor = Color.FromArgb(190, 200, 218), Text = "Noch kein Protokolltest ausgeführt." };
        var test = MakeButton("Firmware-Paket sicher simulieren", 270);
        test.Click += (_, _) =>
        {
            try
            {
                var config = new XboxFirmwareConfiguration(
                    ProtocolVersion: 1,
                    Sensitivity: _sensitivity.Value,
                    DeadzonePercent: _deadzone.Value,
                    ResponseCurve: _curve.SelectedItem?.ToString() ?? "Linear",
                    VibrationPreference: _vibration.Value,
                    LeftTriggerDeadzone: _leftTriggerDeadzone.Value,
                    RightTriggerDeadzone: _rightTriggerDeadzone.Value,
                    OuterDeadzone: _outerDeadzone.Value,
                    ResponseSmoothing: _responseSmoothing.Value);
                var result = XboxFirmwareSandbox.ValidateAndStage(config);
                testResult.Text = $"SIMULATION ERFOLGREICH · Protokoll v{result.ProtocolVersion}\nPaketgröße: {result.PackageBytes} Byte · SHA-256: {result.Sha256}\nStatus: {result.Status}\nEs wurde ausschließlich lokal im Arbeitsspeicher simuliert. Kein Controller wurde beschrieben.";
                testResult.ForeColor = Color.LightGreen;
            }
            catch (Exception ex)
            {
                testResult.Text = "Protokolltest fehlgeschlagen: " + ex.Message;
                testResult.ForeColor = Color.Orange;
            }
        };
        panel.Controls.Add(test);
        panel.Controls.Add(testResult);

        panel.Controls.Add(SectionLabel("UPDATE-SICHERHEIT"));
        panel.Controls.Add(new Label
        {
            AutoSize = true, MaximumSize = new Size(850, 0), ForeColor = Color.Khaki,
            Text = "Vor einem echten Firmware-Update wären ein dokumentierter Hardware-Bootloader, ein herstellerspezifisches Format, signierte Firmware, Geräteidentitätsprüfung, Stromausfall-Schutz und ein Wiederherstellungsweg erforderlich. Diese Voraussetzungen liegen für Xbox-Originalcontroller hier nicht vor. USB/Bluetooth-Verbindung allein bedeutet keine Firmware-Schreibberechtigung."
        });
        page.Controls.Add(panel);
    }

    private void SaveInputSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(InputSettingsPath)!);
            var data = new { MouseSensitivity = _mouseSensitivity.Value, MouseAcceleration = _mouseAcceleration.Value, KeyboardRepeat = _keyboardRepeat.Value, KeyboardDelay = _keyboardDelay.Value };
            File.WriteAllText(InputSettingsPath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            _inputSettingsStatus.Text = "Profil lokal gespeichert. Hinweis: Es ist noch keine systemweite oder spielinterne Änderung aktiv.";
            _inputSettingsStatus.ForeColor = Color.LightGreen;
        }
        catch (Exception ex) { _inputSettingsStatus.Text = "Speichern fehlgeschlagen: " + ex.Message; _inputSettingsStatus.ForeColor = Color.Orange; }
    }

    private void LoadInputSettings()
    {
        try
        {
            if (!File.Exists(InputSettingsPath)) return;
            using var doc = JsonDocument.Parse(File.ReadAllText(InputSettingsPath));
            var root = doc.RootElement;
            if (root.TryGetProperty("MouseSensitivity", out var ms)) _mouseSensitivity.Value = Math.Clamp(ms.GetInt32(), 1, 20);
            if (root.TryGetProperty("MouseAcceleration", out var ma)) _mouseAcceleration.Value = Math.Clamp(ma.GetInt32(), 0, 10);
            if (root.TryGetProperty("KeyboardRepeat", out var kr)) _keyboardRepeat.Value = Math.Clamp(kr.GetInt32(), 1, 10);
            if (root.TryGetProperty("KeyboardDelay", out var kd)) _keyboardDelay.Value = Math.Clamp(kd.GetInt32(), 1, 10);
        }
        catch { _inputSettingsStatus.Text = "Gespeicherte Eingabeprofile konnten nicht geladen werden; Standardwerte werden verwendet."; }
    }

    private static ComboBox MappingCombo()
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
        combo.Items.AddRange(new object[] { "A", "B", "X", "Y", "LB", "RB", "LS", "RS" });
        combo.SelectedIndex = 0;
        return combo;
    }

    private static Control MappingRow(string label, ComboBox combo)
    {
        var row = new FlowLayoutPanel { Width = 520, Height = 42, WrapContents = false, Margin = new Padding(0, 3, 0, 3) };
        row.Controls.Add(new Label { Text = label, Width = 190, Height = 30, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.White });
        row.Controls.Add(combo);
        return row;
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
        _scanProgress.Visible = true;
        _scanBluetooth.Text = "Suche läuft …";
        _status.Text = "Bluetooth scannt aktiv nach Geräten …";
        _status.ForeColor = Color.Khaki;
        try
        {
            var adapterInfo = await BluetoothPairingService.GetAdapterStatusAsync();
            if (!adapterInfo.Available)
            {
                _status.Text = "Kein Bluetooth-Adapter verfügbar";
                _status.ForeColor = Color.Orange;
                _summary.Text = adapterInfo.Message;
                _bluetoothDevices.Items.Clear();
                return;
            }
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
            _status.Text = found.Count > 0 ? $"{found.Count} noch nicht gekoppelte Bluetooth-Geräte gefunden" : "Kein Gerät gefunden – prüfe Kopplungsmodus und Bluetooth";
            _status.ForeColor = found.Count > 0 ? Color.LightGreen : Color.Khaki;
            _summary.Text = found.Count > 0
                ? "Gerät auswählen und „Ausgewähltes Gerät koppeln“ drücken. Doppelklick auf ein Gerät startet die Kopplung ebenfalls."
                : "Kein sichtbares Gerät: Controller erneut in Pairing-Modus setzen, PC-Bluetooth prüfen und den Scan wiederholen. Bereits gekoppelte Geräte stehen in der Windows-Geräteliste.";
        }
        catch (Exception ex)
        {
            _status.Text = "Bluetooth-Suche nicht möglich";
            _status.ForeColor = Color.Orange;
            _summary.Text = ex.Message + " Prüfe, ob Bluetooth am PC eingeschaltet ist und der Controller blinkt. Windows-Bluetooth-Einstellungen sind nur eine optionale Diagnose.";
        }
        finally
        {
            _scanProgress.Visible = false;
            _scanBluetooth.Text = "12-Sekunden-Bluetooth-Scan";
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
            MessageBox.Show(success
                ? $"„{device.Name}“ wurde mit Windows gekoppelt. Die anschließende Spiel-Kompatibilität hängt vom Controller und Spiel ab."
                : $"Windows konnte das Gerät nicht koppeln. Status: {result.Status}",
                "Bluetooth-Kopplung", MessageBoxButtons.OK, success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            await ScanDevicesAsync();
            await ScanBluetoothAsync();
        }
        catch (Exception ex)
        {
            _status.Text = "Kopplung fehlgeschlagen";
            _status.ForeColor = Color.Orange;
            MessageBox.Show("Windows konnte das Gerät nicht koppeln.\n\n" + ex.Message, "Bluetooth-Kopplung", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { _pairSelected.Enabled = true; }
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
                row.SubItems.Add(item.Family);
                row.SubItems.Add(item.Connection);
                row.SubItems.Add(item.Id);
                _devices.Items.Add(row);
            }
            _devices.EndUpdate();
            await RefreshControllerBatteryAsync();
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
            result.Add(new ControllerInfo(name, ClassifyController(name, id), bluetooth ? "Bluetooth" : "Windows / USB / anderes", id));
        }
        return result.OrderBy(x => x.Name).ToList();
    }

    private async Task RefreshControllerBatteryAsync()
    {
        _batteryStatus.Text = "Controller-Akku: Windows-Batterie-Schnittstellen werden abgefragt …";
        try
        {
            var endpoints = await DeviceInformation.FindAllAsync(Battery.GetDeviceSelector());
            var readings = new List<string>();
            foreach (var endpoint in endpoints)
            {
                if (!LooksLikeController(endpoint.Name ?? string.Empty, endpoint.Id ?? string.Empty))
                    continue;

                var battery = await Battery.FromIdAsync(endpoint.Id);
                var report = battery?.GetReport();
                var remaining = report?.RemainingCapacityInMilliwattHours;
                var full = report?.FullChargeCapacityInMilliwattHours;
                if (remaining.HasValue && full.HasValue && full.Value > 0)
                {
                    var percent = Math.Clamp((int)Math.Round(remaining.Value * 100.0 / full.Value), 0, 100);
                    readings.Add($"{endpoint.Name}: {percent}%");
                }
                else
                {
                    readings.Add($"{endpoint.Name}: Akku erkannt, Prozentwert nicht verfügbar");
                }
            }

            _batteryStatus.Text = readings.Count > 0
                ? "Controller-Akku (Windows-Gerätebericht): " + string.Join("  ·  ", readings)
                : "Controller-Akku: Windows meldet für dieses Gerät keinen auslesbaren Akkuwert. Es wird kein Wert geschätzt.";
            _batteryStatus.ForeColor = readings.Any(x => x.Contains("%", StringComparison.Ordinal))
                ? Color.LightGreen : Color.Khaki;
        }
        catch (Exception ex)
        {
            _batteryStatus.Text = "Controller-Akku: Abfrage durch Windows nicht verfügbar (" + ex.Message + ").";
            _batteryStatus.ForeColor = Color.Khaki;
        }
    }

    private static bool LooksLikeController(string name, string id)
    {
        var value = name + " " + id;
        string[] terms = { "gamepad", "game controller", "wireless controller", "dualsense", "dualshock", "xbox", "xinput", "8bitdo", "pro controller", "steam controller", "joy-con", "joystick", "hid-compliant game controller", "hid-compliant game" };
        return terms.Any(term => value.Contains(term, StringComparison.OrdinalIgnoreCase))
            || value.Contains("VID_054C", StringComparison.OrdinalIgnoreCase)
            || value.Contains("VID_045E", StringComparison.OrdinalIgnoreCase);
    }

    private static string ClassifyController(string name, string id)
    {
        var value = name + " " + id;
        if (value.Contains("DualSense", StringComparison.OrdinalIgnoreCase) || value.Contains("VID_054C&PID_0CE6", StringComparison.OrdinalIgnoreCase))
            return "PS5 DualSense";
        if (value.Contains("DualShock", StringComparison.OrdinalIgnoreCase) || value.Contains("VID_054C&PID_05C4", StringComparison.OrdinalIgnoreCase) || value.Contains("VID_054C&PID_09CC", StringComparison.OrdinalIgnoreCase))
            return "PS4 DualShock";
        if (value.Contains("Xbox", StringComparison.OrdinalIgnoreCase) || value.Contains("XInput", StringComparison.OrdinalIgnoreCase) || value.Contains("VID_045E", StringComparison.OrdinalIgnoreCase))
            return "Xbox";
        if (value.Contains("8BitDo", StringComparison.OrdinalIgnoreCase)) return "8BitDo";
        if (value.Contains("Switch", StringComparison.OrdinalIgnoreCase) || value.Contains("Joy-Con", StringComparison.OrdinalIgnoreCase)) return "Nintendo";
        return "HID / Gamepad";
    }

    private void ApplySelectedProfile()
    {
        var game = string.IsNullOrWhiteSpace(_gameProfile.Text) ? "Allgemein" : _gameProfile.Text;
        var name = game + " · " + _profile.Text;
        if (_profiles.TryGetValue(name, out var saved))
        {
            ApplyProfile(saved);
            return;
        }

        var preset = _profile.Text switch
        {
            "Präzision" => new ControllerProfile(name, 3, 12, 50, "Sanft", "A", "B", "X", "Y"),
            "Schnelle Reaktion" => new ControllerProfile(name, 8, 4, 80, "Direkt", "A", "B", "X", "Y"),
            "Custom" => new ControllerProfile(name, 5, 8, 70, "Linear", "A", "B", "X", "Y"),
            _ => new ControllerProfile("Standard", 5, 8, 70, "Linear", "A", "B", "X", "Y")
        };
        ApplyProfile(preset);
    }

    private void ApplyProfile(ControllerProfile data)
    {
        _loadingProfile = true;
        _sensitivity.Value = Math.Clamp(data.Sensitivity, 1, 10);
        _deadzone.Value = Math.Clamp(data.Deadzone, 0, 30);
        _vibration.Value = Math.Clamp(data.Vibration, 0, 100);
        _aimPrecision.Value = Math.Clamp(data.AimPrecision, 0, 100);
        _leftTriggerDeadzone.Value = Math.Clamp(data.LeftTriggerDeadzone, 0, 50);
        _rightTriggerDeadzone.Value = Math.Clamp(data.RightTriggerDeadzone, 0, 50);
        _outerDeadzone.Value = Math.Clamp(data.OuterDeadzone, 80, 100);
        _responseSmoothing.Value = Math.Clamp(data.ResponseSmoothing, 0, 100);
        _curve.SelectedItem = data.Curve;
        SelectMapping(_mapA, data.MapA);
        SelectMapping(_mapB, data.MapB);
        SelectMapping(_mapX, data.MapX);
        SelectMapping(_mapY, data.MapY);
        _loadingProfile = false;
        UpdateValueLabels();
        UpdateTuningPreview();
    }

    private static bool IsValidProfile(ControllerProfile? profile)
    {
        if (profile is null || string.IsNullOrWhiteSpace(profile.Name))
            return false;

        return profile.Curve is "Linear" or "Sanft" or "Direkt"
            && IsValidMapping(profile.MapA)
            && IsValidMapping(profile.MapB)
            && IsValidMapping(profile.MapX)
            && IsValidMapping(profile.MapY);
    }

    private static bool IsValidMapping(string? mapping) =>
        mapping is "A" or "B" or "X" or "Y" or "LB" or "RB" or "LS" or "RS";

    private static void SelectMapping(ComboBox combo, string value)
    {
        var index = combo.Items.IndexOf(value);
        combo.SelectedIndex = index >= 0 ? index : 0;
    }

    private void ExportCurrentProfile()
    {
        var game = string.IsNullOrWhiteSpace(_gameProfile.Text) ? "Allgemein" : _gameProfile.Text;
        var name = game + " · " + (string.IsNullOrWhiteSpace(_profile.Text) ? "Custom" : _profile.Text);
        var profile = new ControllerProfile(name, _sensitivity.Value, _deadzone.Value, _vibration.Value,
            _curve.Text, _mapA.Text, _mapB.Text, _mapX.Text, _mapY.Text, _aimPrecision.Value,
            _leftTriggerDeadzone.Value, _rightTriggerDeadzone.Value, _outerDeadzone.Value, _responseSmoothing.Value);
        using var dialog = new SaveFileDialog
        {
            Title = "Controller-Profil exportieren",
            Filter = "Controller-Profil (*.json)|*.json",
            FileName = "Controller-Profil.json",
            AddExtension = true,
            DefaultExt = "json"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(profile, new JsonSerializerOptions { WriteIndented = true }));
            MessageBox.Show("Profil wurde exportiert. Du kannst die JSON-Datei sichern oder auf einem anderen PC importieren.",
                "Profil exportiert", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Profil konnte nicht exportiert werden: " + ex.Message, "Export fehlgeschlagen",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ImportProfile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Controller-Profil importieren",
            Filter = "Controller-Profil (*.json)|*.json|Alle Dateien (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var imported = JsonSerializer.Deserialize<ControllerProfile>(File.ReadAllText(dialog.FileName));
            if (!IsValidProfile(imported))
                throw new InvalidDataException("Das Profil enthält eine ungültige Stick-Kurve oder Tastenbelegung.");
            var safeName = imported.Name.Trim();
            var profile = imported with
            {
                Name = safeName,
                Sensitivity = Math.Clamp(imported.Sensitivity, 1, 10),
                Deadzone = Math.Clamp(imported.Deadzone, 0, 30),
                Vibration = Math.Clamp(imported.Vibration, 0, 100),
                AimPrecision = Math.Clamp(imported.AimPrecision, 0, 100),
                LeftTriggerDeadzone = Math.Clamp(imported.LeftTriggerDeadzone, 0, 50),
                RightTriggerDeadzone = Math.Clamp(imported.RightTriggerDeadzone, 0, 50),
                OuterDeadzone = Math.Clamp(imported.OuterDeadzone, 80, 100),
                ResponseSmoothing = Math.Clamp(imported.ResponseSmoothing, 0, 100)
            };
            _profiles[safeName] = profile;
            if (!_savedProfile.Items.Contains(safeName)) _savedProfile.Items.Add(safeName);
            Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath)!);
            File.WriteAllText(ProfilePath, JsonSerializer.Serialize(_profiles, new JsonSerializerOptions { WriteIndented = true }));
            _savedProfile.SelectedItem = safeName;
            ApplyProfile(profile);
            MessageBox.Show($"Profil „{safeName}“ wurde geprüft und importiert.", "Profil importiert",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Diese Datei konnte nicht als Controller-Profil importiert werden. " + ex.Message,
                "Import fehlgeschlagen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SaveProfile()
    {
        try
        {
            var game = string.IsNullOrWhiteSpace(_gameProfile.Text) ? "Allgemein" : _gameProfile.Text;
            var name = game + " · " + (string.IsNullOrWhiteSpace(_profile.Text) ? "Custom" : _profile.Text);
            var data = new ControllerProfile(name, _sensitivity.Value, _deadzone.Value, _vibration.Value,
                _curve.Text, _mapA.Text, _mapB.Text, _mapX.Text, _mapY.Text, _aimPrecision.Value,
                _leftTriggerDeadzone.Value, _rightTriggerDeadzone.Value, _outerDeadzone.Value, _responseSmoothing.Value);
            _profiles[name] = data;
            if (!_savedProfile.Items.Contains(name)) _savedProfile.Items.Add(name);
            _savedProfile.SelectedItem = name;
            Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath)!);
            File.WriteAllText(ProfilePath, JsonSerializer.Serialize(_profiles, new JsonSerializerOptions { WriteIndented = true }));
            MessageBox.Show($"Profil „{name}“ wurde auf diesem PC gespeichert.", "Wireless Controller Hub", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show("Profil konnte nicht gespeichert werden: " + ex.Message, "Fehler", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void LoadProfiles()
    {
        try
        {
            if (File.Exists(ProfilePath))
            {
                var loaded = JsonSerializer.Deserialize<Dictionary<string, ControllerProfile>>(File.ReadAllText(ProfilePath));
                if (loaded is not null)
                {
                    foreach (var entry in loaded)
                    {
                        // Ignore malformed or outdated entries instead of silently applying
                        // unknown curves and button mappings to the active controls.
                        if (string.IsNullOrWhiteSpace(entry.Key) || !IsValidProfile(entry.Value))
                            continue;

                        _profiles[entry.Key] = entry.Value! with { Name = entry.Key };
                    }
                }
            }
        }
        catch { /* Invalid profile data must not prevent startup. */ }
        _savedProfile.Items.Clear();
        foreach (var name in _profiles.Keys.OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)) _savedProfile.Items.Add(name);
        ApplySelectedProfile();
    }

    private void UpdateValueLabels()
    {
        _sensitivityValue.Text = $"Wert: {_sensitivity.Value}/10";
        _deadzoneValue.Text = $"Deadzone: {_deadzone.Value}%";
        _vibrationValue.Text = $"Profilwert: {_vibration.Value}%";
        _aimPrecisionValue.Text = $"Feinsteuerung: {_aimPrecision.Value}%";
    }

    private void UpdateTuningPreview()
    {
        UpdateValueLabels();
        var input = _previewInput.Value / 100.0;
        var curve = _curve.Text switch
        {
            "Sanft" => StickCurve.Soft,
            "Direkt" => StickCurve.Direct,
            _ => StickCurve.Linear
        };
        var output = ControllerTuning.TransformAxis(input, _deadzone.Value / 100.0, _sensitivity.Value, curve, _aimPrecision.Value);
        _previewOutput.Text = $"Berechneter Ausgang: {output * 100:0.0}% (simulierter Eingang: {_previewInput.Value}%)";
    }

    private static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var d = Math.Max(2, radius * 2);
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static Label SectionLabel(string text) => new() { Text = text, AutoSize = true, Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Color.FromArgb(126, 177, 255), Margin = new Padding(0, 12, 0, 8) };
    private static Label SettingLabel(string text) => new() { Text = text, AutoSize = true, ForeColor = Color.White, Margin = new Padding(0, 10, 0, 2) };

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

    private static Color ColorFromHue(float hue)
    {
        var h = ((hue % 360f) + 360f) % 360f / 60f;
        var c = 1f; var x = 1f - Math.Abs(h % 2f - 1f);
        var (r, g, b) = h switch { < 1 => (c, x, 0f), < 2 => (x, c, 0f), < 3 => (0f, c, x), < 4 => (0f, x, c), < 5 => (x, 0f, c), _ => (c, 0f, x) };
        return Color.FromArgb((int)(r * 255), (int)(g * 255), (int)(b * 255));
    }

    private sealed record LedPreviewProfile(string Model, string Color, int Brightness, string Effect, DateTimeOffset SavedAt);
    private sealed record ControllerDesign(string Name, string Color, string Finish, int Detail, Dictionary<string, string> ComponentColors, DateTimeOffset SavedAt);
    private sealed record ControllerInfo(string Name, string Family, string Connection, string Id);
    private sealed record ControllerProfile(string Name, int Sensitivity, int Deadzone, int Vibration, string Curve,
        string MapA, string MapB, string MapX, string MapY, int AimPrecision = 0,
        int LeftTriggerDeadzone = 5, int RightTriggerDeadzone = 5, int OuterDeadzone = 100, int ResponseSmoothing = 0);
}


// Lightweight local 3D renderer for the WinForms app: perspective projection, shaded surfaces,
// mouse orbit, separated components and an LED preview. It deliberately does not send HID reports.
internal sealed class Controller3DPreview : Panel
{
    private float _yaw = -0.38f, _pitch = 0.48f;
    private Point _last;
    private bool _dragging;
    public string ModelName { get; set; } = "PS5 DualSense";
    public Color LedColor { get; set; } = Color.DeepSkyBlue;
    public float Brightness { get; set; } = .8f;
    public bool Exploded { get; set; }
    public string Effect { get; set; } = "Dauerlicht";
    public Controller3DPreview()
    {
        DoubleBuffered = true; ResizeRedraw = true; Cursor = Cursors.Hand;
        MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) { _dragging = true; _last = e.Location; Capture = true; } };
        MouseUp += (_, _) => { _dragging = false; Capture = false; };
        MouseMove += (_, e) => { if (_dragging) { _yaw += (e.X - _last.X) * .009f; _pitch = Math.Clamp(_pitch + (e.Y - _last.Y) * .008f, -.2f, 1.15f); _last = e.Location; Invalidate(); } };
    }
    public void ResetView() { _yaw = -.38f; _pitch = .48f; Exploded = false; }
    private PointF Project(float x, float y, float z, float spread = 0)
    {
        if (Exploded) { x += Math.Sign(x == 0 ? 1 : x) * spread * .42f; y += Math.Sign(y == 0 ? 1 : y) * spread * .3f; z += spread * .18f; }
        var cy = MathF.Cos(_yaw); var sy = MathF.Sin(_yaw);
        var rx = x * cy - z * sy; var rz = x * sy + z * cy;
        var cp = MathF.Cos(_pitch); var sp = MathF.Sin(_pitch);
        var ry = y * cp - rz * sp; var depth = y * sp + rz * cp + 10f;
        var scale = Math.Min(Width, Height) * .52f / Math.Max(2.5f, depth);
        return new PointF(Width * .5f + rx * scale, Height * .54f - ry * scale);
    }
    private void Poly(Graphics g, Color color, params (float x,float y,float z)[] points)
    {
        var pts = points.Select(p => Project(p.x,p.y,p.z)).ToArray();
        using var brush = new SolidBrush(color); using var pen = new Pen(ControlPaint.Light(color,.25f),1.2f);
        g.FillPolygon(brush,pts); g.DrawPolygon(pen,pts);
    }
    private void Ellipse3D(Graphics g, float x,float y,float z,float rx,float ry,Color color,float spread=0)
    {
        var c=Project(x,y,z,spread); var a=Project(x+rx,y,z,spread); var b=Project(x,y+ry,z,spread);
        var w=Math.Max(4,Math.Abs(a.X-c.X)*2); var h=Math.Max(4,Math.Abs(b.Y-c.Y)*2);
        var rect=new RectangleF(c.X-w/2,c.Y-h/2,w,h);
        using var brush=new LinearGradientBrush(rect,ControlPaint.Light(color,.32f),ControlPaint.Dark(color,.35f),45f);
        using var pen=new Pen(Color.FromArgb(130,190,195,205),1); g.FillEllipse(brush,rect);g.DrawEllipse(pen,rect);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias; g.Clear(BackColor);
        using(var glow=new SolidBrush(Color.FromArgb(18,LedColor)))g.FillEllipse(glow,Width*.22f,Height*.25f,Width*.56f,Height*.48f);
        using(var shadow=new SolidBrush(Color.FromArgb(90,0,0,0)))g.FillEllipse(shadow,Width*.2f,Height*.73f,Width*.6f,Height*.09f);
        var shell=ModelName.Contains("DualSense")?Color.FromArgb(205,211,221):ModelName.Contains("DualShock")?Color.FromArgb(32,35,43):ModelName.Contains("Xbox")?Color.FromArgb(40,45,48):Color.FromArgb(47,51,58);
        var left=Exploded?1.5f:0f;
        // Ergonomic shell volume, front and rear faces with perspective.
        Poly(g,ControlPaint.Dark(shell,.38f),(-3.3f,-.2f,-.55f),(-2.7f,-1.2f,-.55f),(-1.6f,-1.3f,-.55f),(-1.1f,-.55f,-.55f),(1.1f,-.55f,-.55f),(1.6f,-1.3f,-.55f),(2.7f,-1.2f,-.55f),(3.3f,-.2f,-.55f),(2.7f,.8f,-.55f),(1.6f,1.05f,-.55f),(-1.6f,1.05f,-.55f),(-2.7f,.8f,-.55f));
        Poly(g,ControlPaint.Light(shell,.12f),(-3.3f,-.2f,.25f),(-2.7f,-1.2f,.25f),(-1.6f,-1.3f,.25f),(-1.1f,-.55f,.25f),(1.1f,-.55f,.25f),(1.6f,-1.3f,.25f),(2.7f,-1.2f,.25f),(3.3f,-.2f,.25f),(2.7f,.8f,.25f),(1.6f,1.05f,.25f),(-1.6f,1.05f,.25f),(-2.7f,.8f,.25f));
        // Handles are separated shaded volumes.
        Ellipse3D(g,-2.35f,-1.15f,.05f,.72f,.95f,shell,Exploded?1.5f:0);
        Ellipse3D(g,2.35f,-1.15f,.05f,.72f,.95f,shell,Exploded?1.5f:0);
        // Shoulder buttons and triggers.
        Ellipse3D(g,-2.25f,.82f,.42f,.72f,.19f,Color.FromArgb(70,75,84),Exploded?1.2f:0);
        Ellipse3D(g,2.25f,.82f,.42f,.72f,.19f,Color.FromArgb(70,75,84),Exploded?1.2f:0);
        Ellipse3D(g,-1.25f,-.1f,.42f,.38f,.38f,Color.FromArgb(24,27,32),Exploded?1.0f:0);
        Ellipse3D(g,1.25f,-.1f,.42f,.38f,.38f,Color.FromArgb(24,27,32),Exploded?1.0f:0);
        Ellipse3D(g,-1.25f,-.08f,.58f,.27f,.27f,Color.FromArgb(90,98,110),Exploded?1.0f:0);
        Ellipse3D(g,1.25f,-.08f,.58f,.27f,.27f,Color.FromArgb(90,98,110),Exploded?1.0f:0);
        // D-pad and face buttons.
        Poly(g,Color.FromArgb(18,20,24),(-2.55f,-.1f,.53f),(-2.25f,-.1f,.53f),(-2.25f,.45f,.53f),(-2.55f,.45f,.53f));
        Poly(g,Color.FromArgb(18,20,24),(-2.8f,.08f,.54f),(-2.0f,.08f,.54f),(-2.0f,.28f,.54f),(-2.8f,.28f,.54f));
        var buttonColors=new[]{Color.FromArgb(62,155,105),Color.FromArgb(185,75,82),Color.FromArgb(80,125,195),Color.FromArgb(205,174,75)};
        for(int i=0;i<4;i++){float a=i*MathF.PI/2;Ellipse3D(g,2.25f+MathF.Cos(a)*.34f,.23f+MathF.Sin(a)*.34f,.58f,.14f,.14f,buttonColors[i],Exploded?1.0f:0);}
        // Center touchpad and luminous bar, shown as a glowing LED strip.
        Poly(g,Color.FromArgb(75,80,91),(-.72f,.25f,.57f),(.72f,.25f,.57f),(.72f,.75f,.57f),(-.72f,.75f,.57f));
        var led=Effect=="LED aus"?Color.FromArgb(30,35,42):Color.FromArgb((int)(LedColor.R*Brightness),(int)(LedColor.G*Brightness),(int)(LedColor.B*Brightness));
        using(var ledPen=new Pen(led,Math.Max(2,7*Brightness))){var p1=Project(-1.1f,.91f,.6f);var p2=Project(1.1f,.91f,.6f);g.DrawLine(ledPen,p1,p2);}
        using(var font=new Font("Segoe UI",9,FontStyle.Bold))g.DrawString(Exploded?"3D EXPLOSIONSANSICHT":"ECHTE 3D-PERSPEKTIVE · MAUSZIEHEN ZUM DREHEN",font,Brushes.Gainsboro,14,12);
        using(var small=new Font("Segoe UI",8))g.DrawString("Lokales Konzeptmodell · keine Live-Hardwaredaten",small,Brushes.Gray,14,Height-24);
    }
}

