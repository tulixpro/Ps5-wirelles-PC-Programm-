using System.Security.Cryptography;
using System.Text.Json;

namespace DualSenseWireless;

internal sealed record XboxFirmwareConfiguration(
    int ProtocolVersion,
    int Sensitivity,
    int DeadzonePercent,
    string ResponseCurve,
    int VibrationPreference,
    int LeftTriggerDeadzone,
    int RightTriggerDeadzone,
    int OuterDeadzone,
    int ResponseSmoothing);

internal sealed record XboxFirmwareSimulationResult(
    int ProtocolVersion,
    int PackageBytes,
    string Sha256,
    string Status);

/// <summary>
/// Offline protocol validator only. It never opens a device, sends USB/Bluetooth
/// reports, enters a bootloader, or writes controller firmware.
/// </summary>
internal static class XboxFirmwareSandbox
{
    private const int CurrentProtocolVersion = 1;
    private const int MaximumPackageBytes = 4096;

    public static XboxFirmwareSimulationResult ValidateAndStage(XboxFirmwareConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (configuration.ProtocolVersion != CurrentProtocolVersion)
            throw new InvalidOperationException("Nicht unterstützte Protokollversion.");
        if (configuration.Sensitivity is < 1 or > 10)
            throw new ArgumentOutOfRangeException(nameof(configuration), "Empfindlichkeit muss zwischen 1 und 10 liegen.");
        if (configuration.DeadzonePercent is < 0 or > 30)
            throw new ArgumentOutOfRangeException(nameof(configuration), "Deadzone muss zwischen 0 und 30 Prozent liegen.");
        if (configuration.VibrationPreference is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(configuration), "Vibrationswert muss zwischen 0 und 100 liegen.");
        if (configuration.LeftTriggerDeadzone is < 0 or > 50 || configuration.RightTriggerDeadzone is < 0 or > 50)
            throw new ArgumentOutOfRangeException(nameof(configuration), "Trigger-Deadzones müssen zwischen 0 und 50 Prozent liegen.");
        if (configuration.OuterDeadzone is < 80 or > 100)
            throw new ArgumentOutOfRangeException(nameof(configuration), "Stick-Maximalbereich muss zwischen 80 und 100 Prozent liegen.");
        if (configuration.ResponseSmoothing is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(configuration), "Eingabe-Glättung muss zwischen 0 und 100 liegen.");
        if (configuration.ResponseCurve is not ("Linear" or "Sanft" or "Direkt"))
            throw new ArgumentException("Unbekannte Reaktionskurve.", nameof(configuration));

        var package = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Magic = "WCH-XBOX-CONFIG",
            SchemaVersion = configuration.ProtocolVersion,
            Target = "simulation-only",
            Configuration = configuration
        });
        if (package.Length > MaximumPackageBytes)
            throw new InvalidOperationException("Das Testpaket überschreitet die erlaubte Größe.");

        return new XboxFirmwareSimulationResult(
            configuration.ProtocolVersion,
            package.Length,
            Convert.ToHexString(SHA256.HashData(package)),
            "VALIDIERT – nur lokaler Sandbox-Test, kein Hardware-Flash");
    }
}
