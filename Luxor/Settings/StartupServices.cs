using System;
using Microsoft.Win32;

namespace Luxor.Settings;

public interface IStartupServices
{
    bool IsEnabled { get; }
    void SetEnabled(bool isEnabled);
}

/// <summary>Starts Luxor with the Windows session, through the current user's Run registry key.</summary>
public sealed class StartupServices : IStartupServices
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    private readonly string _valueName;

    public StartupServices(string valueName = "Luxor")
    {
        _valueName = valueName;
    }

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(_valueName) is not null;
        }
    }

    public void SetEnabled(bool isEnabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (isEnabled)
        {
            key.SetValue(_valueName, $"\"{Environment.ProcessPath}\"");
        }
        else
        {
            key.DeleteValue(_valueName, throwOnMissingValue: false);
        }
    }
}
