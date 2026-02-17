using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using LinkPilot.Core.Rules;

namespace LinkPilot.Infrastructure.Storage;

public sealed class JsonRuleStore : IRuleStore
{
    private readonly string _rulesPath;

    public JsonRuleStore(string baseDirectory)
    {
        _rulesPath = Path.Combine(baseDirectory, "rules.json");
    }

    public RulesConfig Load()
    {
        if (!File.Exists(_rulesPath))
        {
            return new RulesConfig();
        }

        try
        {
            var json = File.ReadAllText(_rulesPath);
            var config = JsonSerializer.Deserialize<RulesConfig>(json) ?? new RulesConfig();
            config.Rules ??= new List<BrowserRule>();
            return config;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to read rules file: {ex.Message}");
            return new RulesConfig();
        }
    }

    public void Save(RulesConfig config)
    {
        config.Rules ??= new List<BrowserRule>();
        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_rulesPath, json);
    }
}

