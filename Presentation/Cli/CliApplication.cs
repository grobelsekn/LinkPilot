using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using LinkPilot.Core.Browsers;
using LinkPilot.Core.Routing;
using LinkPilot.Core.Rules;

namespace LinkPilot.Presentation.Cli;

public sealed class CliApplication
{
    private readonly BrowserCatalogService _browserCatalog;
    private readonly IBrowserManifestStore _manifestStore;
    private readonly IRuleStore _ruleStore;
    private readonly RoutingService _routingService;
    private readonly IBrowserRegistrationService _registrationService;

    public CliApplication(
        BrowserCatalogService browserCatalog,
        IBrowserManifestStore manifestStore,
        IRuleStore ruleStore,
        RoutingService routingService,
        IBrowserRegistrationService registrationService)
    {
        _browserCatalog = browserCatalog;
        _manifestStore = manifestStore;
        _ruleStore = ruleStore;
        _routingService = routingService;
        _registrationService = registrationService;
    }

    public void Execute(string[] args)
    {
        if (args.Length == 0)
        {
            PrintRequirements();
            return;
        }

        if (args[0].StartsWith("-", StringComparison.OrdinalIgnoreCase))
        {
            if (!TryHandleCommand(args))
            {
                Console.WriteLine($"Unknown option '{args[0]}'.");
                PrintRequirements();
            }

            return;
        }

        HandleUrlLaunch(args[0]);
    }

    private bool TryHandleCommand(string[] args)
    {
        if (Matches(args[0], "-scan"))
        {
            HandleScan();
            return true;
        }

        if (Matches(args[0], "-list-browsers"))
        {
            ListBrowsers();
            return true;
        }

        if (Matches(args[0], "-list-rules"))
        {
            ListRules();
            return true;
        }

        if (Matches(args[0], "-remove-rule"))
        {
            RemoveRule(args);
            return true;
        }

        if (Matches(args[0], "-add"))
        {
            AddRule(args);
            return true;
        }

        if (Matches(args[0], "-default"))
        {
            SetDefaultBrowser(args);
            return true;
        }

        if (Matches(args[0], "-register"))
        {
            RegisterLinkPilotBrowser();
            return true;
        }

        if (Matches(args[0], "-unregister"))
        {
            UnregisterLinkPilotBrowser();
            return true;
        }

        if (Matches(args[0], "-register-default"))
        {
            RegisterLinkPilotAsDefaultBrowser();
            return true;
        }

        return false;
    }

    private void HandleScan()
    {
        if (!EnsureWindows("The -scan option is only supported on Windows."))
        {
            return;
        }

        try
        {
            var changes = _browserCatalog.RefreshManifest();
            if (changes.Count == 0)
            {
                Console.WriteLine("No browser entries added or modified.");
                return;
            }

            foreach (var change in changes)
            {
                Console.WriteLine(change);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to scan browsers: {ex.Message}");
        }
    }

    private void ListBrowsers()
    {
        var manifest = _manifestStore.Load();
        if (manifest.Count == 0)
        {
            Console.WriteLine("No browsers recorded. Run -scan first.");
            return;
        }

        var rules = _ruleStore.Load();
        if (!string.IsNullOrWhiteSpace(rules.DefaultBrowser))
        {
            Console.WriteLine($"Default browser: {rules.DefaultBrowser}");
        }

        Console.WriteLine("Known browsers:");
        var ordered = new List<string>(manifest.Keys);
        ordered.Sort(StringComparer.OrdinalIgnoreCase);
        foreach (var name in ordered)
        {
            Console.WriteLine($"- {name}: {manifest[name]}");
        }
    }

    private void ListRules()
    {
        var config = _ruleStore.Load();
        if (config.Rules == null || config.Rules.Count == 0)
        {
            Console.WriteLine("No routing rules defined.");
            return;
        }

        Console.WriteLine("Routing rules:");
        for (var i = 0; i < config.Rules.Count; i++)
        {
            var rule = config.Rules[i];
            Console.WriteLine($"{i + 1}. '{rule.Match}' -> {rule.Browser}");
        }
    }

    private void RemoveRule(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: -remove-rule <number>");
            return;
        }

        if (!int.TryParse(args[1], out var ruleNumber) || ruleNumber <= 0)
        {
            Console.WriteLine("Rule number must be a positive integer.");
            return;
        }

        var config = _ruleStore.Load();
        if (config.Rules == null || config.Rules.Count < ruleNumber)
        {
            Console.WriteLine($"Rule #{ruleNumber} does not exist.");
            return;
        }

        var removed = config.Rules[ruleNumber - 1];
        config.Rules.RemoveAt(ruleNumber - 1);
        _ruleStore.Save(config);
        Console.WriteLine($"Removed rule #{ruleNumber}: '{removed.Match}' -> {removed.Browser}");
    }

    private void AddRule(string[] args)
    {
        if (args.Length < 3)
        {
            Console.WriteLine("Usage: -add <match> <browser>");
            return;
        }

        var match = args[1];
        var browserName = args[2];
        var manifest = _manifestStore.Load();
        if (!manifest.ContainsKey(browserName))
        {
            Console.WriteLine($"Browser '{browserName}' not found in browser.json. Run -scan.");
            return;
        }

        var config = _ruleStore.Load();
        config.Rules ??= new List<BrowserRule>();

        var existing = config.Rules.FirstOrDefault(r => r.Match.Equals(match, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            config.Rules.Add(new BrowserRule { Match = match, Browser = browserName });
        }
        else
        {
            existing.Browser = browserName;
        }

        _ruleStore.Save(config);
        Console.WriteLine($"Rule saved: '{match}' -> {browserName}");
    }

    private void SetDefaultBrowser(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: -default <browser>");
            return;
        }

        var browserName = args[1];
        var manifest = _manifestStore.Load();
        if (!manifest.ContainsKey(browserName))
        {
            Console.WriteLine($"Browser '{browserName}' not found in browser.json. Run -scan.");
            return;
        }

        var config = _ruleStore.Load();
        config.DefaultBrowser = browserName;
        _ruleStore.Save(config);
        Console.WriteLine($"Default browser set to {browserName}.");
    }

    private void RegisterLinkPilotBrowser()
    {
        if (!EnsureWindows("The -register option is only supported on Windows."))
        {
            return;
        }

        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
        {
            Console.WriteLine("Unable to determine LinkPilot executable path.");
            return;
        }

        if (_registrationService.IsRegistered())
        {
            Console.WriteLine("LinkPilot is already registered as a browser.");
            return;
        }

        try
        {
            _registrationService.RegisterBrowser(executablePath);
            Console.WriteLine("LinkPilot registered as a browser. Adjust defaults in Windows Settings.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to register LinkPilot: {ex.Message}");
        }
    }

    private void UnregisterLinkPilotBrowser()
    {
        if (!EnsureWindows("The -unregister option is only supported on Windows."))
        {
            return;
        }

        if (!_registrationService.IsRegistered())
        {
            Console.WriteLine("LinkPilot is not currently registered as a browser.");
            return;
        }

        try
        {
            _registrationService.UnregisterBrowser();
            Console.WriteLine("LinkPilot unregistered as a browser.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to unregister LinkPilot: {ex.Message}");
        }
    }

    private void RegisterLinkPilotAsDefaultBrowser()
    {
        if (!EnsureWindows("The -register-default option is only supported on Windows."))
        {
            return;
        }

        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
        {
            Console.WriteLine("Unable to determine LinkPilot executable path.");
            return;
        }

        try
        {
            if (!_registrationService.IsRegistered())
            {
                _registrationService.RegisterBrowser(executablePath);
            }

            _registrationService.SetAsDefaultBrowser();
            Console.WriteLine("LinkPilot registration refreshed. Windows default-apps settings opened.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to set LinkPilot as default: {ex.Message}");
        }
    }

    private void HandleUrlLaunch(string rawInput)
    {
        if (!TryGetValidUrl(rawInput, out var url))
        {
            PrintRequirements();
            return;
        }

        var manifest = _manifestStore.Load();
        if (manifest.Count == 0)
        {
            Console.WriteLine("No browsers recorded. Run -scan first.");
            return;
        }

        var rules = _ruleStore.Load();
        var selection = _routingService.ResolveBrowserChoice(url!, manifest, rules);
        if (selection is null)
        {
            Console.WriteLine("Unable to determine which browser to use. Run -scan first.");
            return;
        }

        Console.WriteLine(selection.Message);
        OpenInBrowser(url!, selection.BrowserPath);
    }

    private static void OpenInBrowser(Uri url, string? browserExecutable)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(browserExecutable))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = browserExecutable,
                    Arguments = url.AbsoluteUri,
                    UseShellExecute = false,
                });
                return;
            }

            Process.Start(new ProcessStartInfo(url.AbsoluteUri)
            {
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to open browser: {ex.Message}");
        }
    }

    private static bool TryGetValidUrl(string input, out Uri? url)
    {
        url = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var candidate = EnsureScheme(input.Trim());
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var parsed) || string.IsNullOrWhiteSpace(parsed.Host))
        {
            return false;
        }

        url = parsed;
        return true;
    }

    private static string EnsureScheme(string value)
    {
        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        return $"https://{value}";
    }

    private static bool Matches(string candidate, string expected)
        => candidate.Equals(expected, StringComparison.OrdinalIgnoreCase);

    private static bool EnsureWindows(string message)
    {
        if (OperatingSystem.IsWindows())
        {
            return true;
        }

        Console.WriteLine(message);
        return false;
    }

    private static void PrintRequirements()
    {
        Console.WriteLine("Please provide a valid URL, e.g., example.com, www.example.com, or https://www.example.com");
        Console.WriteLine("Use -scan to refresh browser.json from Windows registered browsers.");
        Console.WriteLine("Use -add <match> <browser> to route certain URLs to a browser.");
        Console.WriteLine("Use -default <browser> to configure the fallback browser.");
        Console.WriteLine("Use -list-rules to review numbered routing rules.");
        Console.WriteLine("Use -remove-rule <number> to delete a rule.");
        Console.WriteLine("Use -register to register LinkPilot as a Windows browser.");
        Console.WriteLine("Use -unregister to remove LinkPilot's browser registration.");
        Console.WriteLine("Use -register-default to register and launch the Windows default-apps UI.");
        Console.WriteLine("Use -list-browsers to view saved browser entries.");
    }
}

