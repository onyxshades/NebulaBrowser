using System.IO;
using System.Text.Json;
using NebulaApp.Models;

namespace NebulaApp.Services;

public sealed class PreferencesStore
{
    private readonly string _path;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public PreferencesStore(string folder) => _path = Path.Combine(folder, "settings.json");

    public BrowserPreferences Load()
    {
        try
        {
            if (!File.Exists(_path)) return new BrowserPreferences();
            return JsonSerializer.Deserialize<BrowserPreferences>(File.ReadAllText(_path)) ?? new BrowserPreferences();
        }
        catch (JsonException) { return new BrowserPreferences(); }
        catch (IOException) { return new BrowserPreferences(); }
    }

    public void Save(BrowserPreferences preferences)
    {
        var temporaryPath = _path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(preferences, JsonOptions));
        File.Move(temporaryPath, _path, true);
    }
}
