using System;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using Luxor.Services;

namespace Luxor.Controller;

/// <summary>
/// Brightness goes through WMI, which covers built-in laptop panels but usually not external monitors.
/// Colours go through the GDI gamma ramp.
/// </summary>
public sealed class WindowsDisplayController : IDisplayController
{
    private static readonly ManagementScope WmiScope = new(@"\\.\root\wmi");

    public int? GetBrightness()
    {
        try
        {
            using var monitors = new ManagementClass("WmiMonitorBrightness") { Scope = WmiScope };
            using var instances = monitors.GetInstances();
            foreach (ManagementBaseObject instance in instances)
            {
                using (instance)
                {
                    return (byte)instance.GetPropertyValue("CurrentBrightness");
                }
            }
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"This display does not expose its brightness: {ex.Message}");
        }

        return null;
    }

    public bool SetBrightness(int brightness)
    {
        bool isChanged = false;
        try
        {
            using var monitors = new ManagementClass("WmiMonitorBrightnessMethods") { Scope = WmiScope };
            using var instances = monitors.GetInstances();
            foreach (ManagementObject instance in instances)
            {
                using (instance)
                {
                    instance.InvokeMethod("WmiSetBrightness", [uint.MaxValue, (byte)brightness]);
                    isChanged = true;
                }
            }
        }
        catch (Exception ex) when (ex is ManagementException or COMException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"The brightness could not be changed: {ex.Message}");
        }

        return isChanged;
    }

    public bool SetGammaRamp(GammaRamp ramp)
    {
        IntPtr hdc = NativeMethods.GetDC(IntPtr.Zero);
        if (hdc == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            var nativeRamp = new NativeMethods.RAMP { Red = ramp.Red, Green = ramp.Green, Blue = ramp.Blue };
            bool isApplied = NativeMethods.SetDeviceGammaRamp(hdc, ref nativeRamp);
            if (!isApplied)
            {
                Trace.TraceWarning("Windows refused the gamma ramp. See GdiIcmGammaRange in the README.");
            }

            return isApplied;
        }
        finally
        {
            NativeMethods.ReleaseDC(IntPtr.Zero, hdc);
        }
    }
}
