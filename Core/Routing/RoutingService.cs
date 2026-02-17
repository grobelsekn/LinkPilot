using System;
using System.Collections.Generic;
using LinkPilot.Core.Rules;

namespace LinkPilot.Core.Routing;

public sealed class RoutingService
{
    public BrowserSelection? ResolveBrowserChoice(Uri url, Dictionary<string, string> manifest, RulesConfig config)
    {
        var urlText = url.AbsoluteUri;
        if (config.Rules is { Count: > 0 })
        {
            foreach (var rule in config.Rules)
            {
                if (string.IsNullOrWhiteSpace(rule.Match) || string.IsNullOrWhiteSpace(rule.Browser))
                {
                    continue;
                }

                if (!urlText.Contains(rule.Match, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (manifest.TryGetValue(rule.Browser, out var path))
                {
                    return new BrowserSelection(rule.Browser, path, $"Rule '{rule.Match}' matched. Launching with {rule.Browser}.");
                }

                var fallback = GetFallbackBrowserName(config, manifest);
                if (fallback != null && manifest.TryGetValue(fallback, out var fallbackPath))
                {
                    return new BrowserSelection(fallback, fallbackPath, $"Rule '{rule.Match}' requested {rule.Browser}, but it was not available. Using fallback {fallback}.");
                }

                return null;
            }
        }

        var fallbackName = GetFallbackBrowserName(config, manifest);
        if (fallbackName != null && manifest.TryGetValue(fallbackName, out var browserPath))
        {
            return new BrowserSelection(fallbackName, browserPath, $"Using fallback browser {fallbackName}.");
        }

        return null;
    }

    public string? GetFallbackBrowserName(RulesConfig config, Dictionary<string, string> manifest)
    {
        if (!string.IsNullOrWhiteSpace(config.DefaultBrowser) && manifest.ContainsKey(config.DefaultBrowser))
        {
            return config.DefaultBrowser;
        }

        var ordered = new List<string>(manifest.Keys);
        ordered.Sort(StringComparer.OrdinalIgnoreCase);
        return ordered.FirstOrDefault();
    }
}

