using Luxor.Services;

namespace Luxor.Controller;

/// <summary>The only door to the screen. A display that refuses a change is reported, never thrown.</summary>
public interface IDisplayController
{
    /// <returns>The brightness from 0 to 100, or null when the display does not expose it.</returns>
    int? GetBrightness();

    bool SetBrightness(int brightness);

    bool SetGammaRamp(GammaRamp ramp);
}
