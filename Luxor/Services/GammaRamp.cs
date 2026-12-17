using System;

namespace Luxor.Services;

/// <summary>
/// The three 256-entry lookup tables that Windows applies to each colour channel.
/// </summary>
public sealed class GammaRamp
{
    public const int Size = 256;

    // 255 * 257 = 65535: the identity ramp uses the full 16-bit range.
    private const int IdentityStep = 257;

    private GammaRamp(ushort[] red, ushort[] green, ushort[] blue)
    {
        Red = red;
        Green = green;
        Blue = blue;
    }

    public ushort[] Red { get; }
    public ushort[] Green { get; }
    public ushort[] Blue { get; }

    /// <summary>Builds a ramp that only lowers the blue channel.</summary>
    /// <param name="percent">0 leaves the colours unchanged, 100 removes blue completely.</param>
    public static GammaRamp WithBlueReduction(int percent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(percent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percent, 100);

        var red = new ushort[Size];
        var green = new ushort[Size];
        var blue = new ushort[Size];
        for (int i = 0; i < Size; i++)
        {
            int value = i * IdentityStep;
            red[i] = green[i] = (ushort)value;
            blue[i] = (ushort)(value * (100 - percent) / 100);
        }

        return new GammaRamp(red, green, blue);
    }
}
