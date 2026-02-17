namespace LinkPilot.Core.Browsers;

public interface IBrowserDiscoveryService
{
    IReadOnlyList<BrowserRecord> DiscoverBrowsers();
}

