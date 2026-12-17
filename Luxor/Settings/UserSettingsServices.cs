using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace Luxor.Settings;

/// <summary>Reads and writes the settings as a JSON file.</summary>
public sealed class UserSettingsServices
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _path;

    public UserSettingsServices(string path)
    {
        _path = path;
    }

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Luxor", "config.json");

    /// <returns>The saved settings, or the default ones when the file is missing or not usable.</returns>
    public UserSettings Load()
    {
        try
        {
            if (File.Exists(_path)
                && JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(_path)) is { IsValid: true } settings)
            {
                return settings;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Trace.TraceWarning($"The settings could not be read, default values are used: {ex.Message}");
        }

        return new UserSettings();
    }

    public bool Save(UserSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.WriteAllText(_path, JsonSerializer.Serialize(settings, JsonOptions));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning($"The settings could not be saved: {ex.Message}");
            return false;
        }
    }
}
