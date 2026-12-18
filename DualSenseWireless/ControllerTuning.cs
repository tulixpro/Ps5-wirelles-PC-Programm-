namespace DualSenseWireless;

internal enum StickCurve
{
    Linear,
    Soft,
    Direct
}

/// <summary>
/// Pure stick-axis transformation used by the profile preview.
/// This is not yet connected to a live controller-to-game output pipeline.
/// </summary>
internal static class ControllerTuning
{
    public static double TransformAxis(double input, double deadzone, int sensitivity, StickCurve curve)
    {
        input = Math.Clamp(input, -1.0, 1.0);
        deadzone = Math.Clamp(deadzone, 0.0, 0.95);
        sensitivity = Math.Clamp(sensitivity, 1, 10);

        var magnitude = Math.Abs(input);
        if (magnitude <= deadzone)
            return 0.0;

        var normalized = (magnitude - deadzone) / (1.0 - deadzone);
        var exponent = curve switch
        {
            StickCurve.Soft => 1.55,
            StickCurve.Direct => 0.68,
            _ => 1.0
        };

        var sensitivityMultiplier = 0.5 + (sensitivity * 0.15);
        var output = Math.Pow(normalized, exponent) * sensitivityMultiplier;
        return Math.CopySign(Math.Clamp(output, 0.0, 1.0), input);
    }
}
