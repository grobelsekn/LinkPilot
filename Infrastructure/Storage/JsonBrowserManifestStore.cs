using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using LinkPilot.Core.Browsers;

namespace LinkPilot.Infrastructure.Storage;

public sealed class JsonBrowserManifestStore : IBrowserManifestStore
{
    private readonly string _manifestPath;

    public JsonBrowserManifestStore(string baseDirectory)
    {
        _manifestPath = Path.Combine(baseDirectory, "browser.json");
    }

    public Dictionary<string, string> Load()
    {
        if (!File.Exists(_manifestPath))
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        try
        {
            var json = File.ReadAllText(_manifestPath);
            var data = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            return data != null
                ? new Dictionary<string, string>(data, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to read existing browser manifest: {ex.Message}");
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public void Save(Dictionary<string, string> manifest)
    {
        var json = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_manifestPath, json);
    }
}

