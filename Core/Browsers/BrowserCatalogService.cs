using System.Collections.Generic;

namespace LinkPilot.Core.Browsers;

public sealed class BrowserCatalogService
{
    private readonly IBrowserDiscoveryService _discoveryService;
    private readonly IBrowserManifestStore _manifestStore;

    public BrowserCatalogService(IBrowserDiscoveryService discoveryService, IBrowserManifestStore manifestStore)
    {
        _discoveryService = discoveryService;
        _manifestStore = manifestStore;
    }

    public IReadOnlyList<string> RefreshManifest()
    {
        var discovered = _discoveryService.DiscoverBrowsers();
        var manifest = _manifestStore.Load();
        var changes = new List<string>();

        foreach (var browser in discovered)
        {
            if (string.IsNullOrWhiteSpace(browser.Name) || string.IsNullOrWhiteSpace(browser.ExecutablePath))
            {
                continue;
            }

            var hasExisting = manifest.TryGetValue(browser.Name, out var existingPath);
            if (!hasExisting || !string.Equals(existingPath, browser.ExecutablePath, StringComparison.OrdinalIgnoreCase))
            {
                manifest[browser.Name] = browser.ExecutablePath;
                var changeType = hasExisting ? "Updated" : "Added";
                changes.Add($"{changeType} {browser.Name}: {browser.ExecutablePath}");
            }
        }

        if (changes.Count > 0)
        {
            _manifestStore.Save(manifest);
        }

        return changes;
    }
}

