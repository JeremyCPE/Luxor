using System;
using System.Collections.Generic;
using System.IO;
using Luxor.Controller;
using Luxor.Services;
using Luxor.Settings;

namespace Luxor.Test;

internal sealed class FakeDisplay : IDisplayController
{
    public int? Brightness { get; set; } = 60;
    public List<GammaRamp> Ramps { get; } = [];
    public bool ThrowsOnGamma { get; set; }

    /// <summary>Blue reduction of the last ramp, read back from the ramp itself.</summary>
    public int LastBlueReduction => (int)Math.Round(100 - Ramps[^1].Blue[255] * 100.0 / ushort.MaxValue);

    public int? GetBrightness() => Brightness;

    public bool SetBrightness(int brightness)
    {
        Brightness = brightness;
        return true;
    }

    public bool SetGammaRamp(GammaRamp ramp)
    {
        if (ThrowsOnGamma)
        {
            throw new InvalidOperationException("The driver failed.");
        }

        Ramps.Add(ramp);
        return true;
    }
}

internal sealed class FakeStartup : IStartupServices
{
    public bool IsEnabled { get; private set; }
    public void SetEnabled(bool isEnabled) => IsEnabled = isEnabled;
}

internal sealed class TemporaryFolder : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("luxor-");

    public string ConfigPath => Path.Combine(_folder.FullName, "sub", "config.json");

    public void Dispose() => _folder.Delete(recursive: true);
}
