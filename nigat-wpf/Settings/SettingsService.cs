using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nigat.Settings;

/// <summary>
/// Loads and persists Nigat settings atomically to %APPDATA%\Nigat\settings.json.
/// </summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _sync = new();

    public string SettingsFilePath { get; }

    public NigatSettings Current { get; private set; }

    public event Action<NigatSettings>? SettingsChanged;

    public SettingsService(string? settingsFilePath = null)
    {
        SettingsFilePath = string.IsNullOrWhiteSpace(settingsFilePath)
            ? GetDefaultFilePath()
            : settingsFilePath;

        Current = LoadFromDisk();
    }

    public static string GetDefaultFilePath()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "Nigat", "settings.json");
    }

    public NigatSettings LoadFromDisk()
    {
        lock (_sync)
        {
            try
            {
                if (!File.Exists(SettingsFilePath))
                {
                    var defaults = new NigatSettings();
                    defaults.Normalize();
                    Current = defaults;
                    return Current;
                }

                string json = File.ReadAllText(SettingsFilePath, Encoding.UTF8);
                var loaded = JsonSerializer.Deserialize<NigatSettings>(json, JsonOptions) ?? new NigatSettings();
                loaded.Normalize();
                Current = loaded;
                return Current;
            }
            catch
            {
                var fallback = new NigatSettings();
                fallback.Normalize();
                Current = fallback;
                return Current;
            }
        }
    }

    public void Save(NigatSettings updated)
    {
        ArgumentNullException.ThrowIfNull(updated);

        NigatSettings snapshot = updated.Clone();
        snapshot.Normalize();

        lock (_sync)
        {
            string? dir = Path.GetDirectoryName(SettingsFilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(snapshot, JsonOptions);
            string tempPath = SettingsFilePath + ".tmp";
            File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(tempPath, SettingsFilePath, overwrite: true);

            Current = snapshot;
        }

        SettingsChanged?.Invoke(snapshot);
    }

    public void Update(Action<NigatSettings> mutator)
    {
        ArgumentNullException.ThrowIfNull(mutator);
        NigatSettings copy = Current.Clone();
        mutator(copy);
        Save(copy);
    }
}
