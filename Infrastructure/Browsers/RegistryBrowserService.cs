using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using LinkPilot.Core.Browsers;

namespace LinkPilot.Infrastructure.Browsers;
public sealed class RegistryBrowserService : IBrowserRegistrationService, IBrowserDiscoveryService
{
    private const string BrowserKeyName = "LinkPilot";
    private const string BrowserKeyPath = $"Software\\Clients\\StartMenuInternet\\{BrowserKeyName}";
    private const string ProgId = "LinkPilotURL";

    public void RegisterBrowser(string executablePath, string displayName = "LinkPilot")
    {
        if (!File.Exists(executablePath))
        {
            throw new FileNotFoundException($"Executable not found: {executablePath}", executablePath);
        }

        WriteBrowserRegistration(executablePath, displayName);
        WriteProgIdRegistration(executablePath, displayName);
        WriteRegisteredApplicationsEntry(displayName);
        WriteAppPathEntry(executablePath);
    }

    public void UnregisterBrowser()
    {
        Registry.CurrentUser.DeleteSubKeyTree(BrowserKeyPath, throwOnMissingSubKey: false);
        Registry.CurrentUser.DeleteSubKeyTree($"Software\\Classes\\{ProgId}", throwOnMissingSubKey: false);

        using var registeredApps = Registry.CurrentUser.OpenSubKey("Software\\RegisteredApplications", writable: true);
        registeredApps?.DeleteValue(BrowserKeyName, throwOnMissingValue: false);
    }

    public bool IsRegistered()
    {
        using var browserKey = Registry.CurrentUser.OpenSubKey(BrowserKeyPath);
        using var progIdKey = Registry.CurrentUser.OpenSubKey($"Software\\Classes\\{ProgId}");
        return browserKey is not null && progIdKey is not null;
    }

    public void SetAsDefaultBrowser()
    {
        using var defaultKey = Registry.CurrentUser.CreateSubKey("Software\\Clients\\StartMenuInternet");
        defaultKey.SetValue(string.Empty, BrowserKeyName);

        _ = Process.Start(new ProcessStartInfo
        {
            FileName = "ms-settings:defaultapps",
            UseShellExecute = true,
        });
    }

    public IReadOnlyList<BrowserRecord> DiscoverBrowsers()
    {
        var browsers = new Dictionary<string, BrowserRecord>(StringComparer.OrdinalIgnoreCase);
        foreach (var hive in new[] { RegistryHive.LocalMachine, RegistryHive.CurrentUser })
        {
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                CollectBrowsers(hive, view, browsers);
            }
        }

        return browsers.Values.ToList();
    }

    private static void WriteBrowserRegistration(string executablePath, string displayName)
    {
        using var browserKey = Registry.CurrentUser.CreateSubKey(BrowserKeyPath);
        browserKey.SetValue(string.Empty, displayName);

        using (var iconKey = browserKey.CreateSubKey("DefaultIcon"))
        {
            iconKey.SetValue(string.Empty, $"\"{executablePath}\",0");
        }

        using (var commandKey = browserKey.CreateSubKey(@"shell\\open\\command"))
        {
            commandKey.SetValue(string.Empty, $"\"{executablePath}\" \"%1\"");
        }

        using var capabilitiesKey = browserKey.CreateSubKey("Capabilities");
        capabilitiesKey.SetValue("ApplicationName", displayName);
        capabilitiesKey.SetValue("ApplicationDescription", "LinkPilot custom browser");
        capabilitiesKey.SetValue("ApplicationIcon", $"\"{executablePath}\",0");

        using var urlAssocKey = capabilitiesKey.CreateSubKey("URLAssociations");
        urlAssocKey.SetValue("http", ProgId);
        urlAssocKey.SetValue("https", ProgId);
    }

    private static void WriteProgIdRegistration(string executablePath, string displayName)
    {
        using var progIdKey = Registry.CurrentUser.CreateSubKey($"Software\\Classes\\{ProgId}");
        progIdKey.SetValue(string.Empty, $"{displayName} Document");

        using var iconKey = progIdKey.CreateSubKey("DefaultIcon");
        iconKey.SetValue(string.Empty, $"\"{executablePath}\",0");

        using var commandKey = progIdKey.CreateSubKey(@"shell\\open\\command");
        commandKey.SetValue(string.Empty, $"\"{executablePath}\" \"%1\"");
    }

    private static void WriteRegisteredApplicationsEntry(string displayName)
    {
        using var registeredApps = Registry.CurrentUser.CreateSubKey("Software\\RegisteredApplications");
        registeredApps.SetValue(displayName, $"{BrowserKeyPath}\\Capabilities");
    }

    private static void WriteAppPathEntry(string executablePath)
    {
        using var appPathKey = Registry.CurrentUser.CreateSubKey(@"Software\\Microsoft\\Windows\\CurrentVersion\\App Paths\\LinkPilot.exe");
        appPathKey.SetValue(string.Empty, executablePath);
        var directory = Path.GetDirectoryName(executablePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            appPathKey.SetValue("Path", directory);
        }
    }

    private static void CollectBrowsers(RegistryHive hive, RegistryView view, IDictionary<string, BrowserRecord> accumulator)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var startMenuKey = baseKey.OpenSubKey(@"Software\\Clients\\StartMenuInternet");
            if (startMenuKey is null)
            {
                return;
            }

            foreach (var subKeyName in startMenuKey.GetSubKeyNames())
            {
                using var browserKey = startMenuKey.OpenSubKey(subKeyName);
                if (browserKey is null)
                {
                    continue;
                }

                var displayName = browserKey.GetValue(null) as string ?? subKeyName;
                var normalizedName = SimplifyBrowserName(displayName);
                var executablePath = ReadExecutablePath(browserKey);
                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    continue;
                }

                accumulator[normalizedName] = new BrowserRecord(normalizedName, executablePath);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to enumerate browsers from {hive} ({view}): {ex.Message}");
        }
    }

    private static string? ReadExecutablePath(RegistryKey browserKey)
    {
        using var commandKey = browserKey.OpenSubKey(@"shell\\open\\command");
        var rawCommand = commandKey?.GetValue(null) as string;
        if (string.IsNullOrWhiteSpace(rawCommand))
        {
            return null;
        }

        var match = Regex.Match(rawCommand, "\"(?<path>[^\"]+)\"");
        if (match.Success)
        {
            return match.Groups["path"].Value;
        }

        var segments = rawCommand.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length > 0 ? segments[0] : null;
    }

    private static string SimplifyBrowserName(string displayName)
    {
        var candidates = new (string Match, string ShortName)[]
        {
            ("chrome", "Chrome"),
            ("edge", "Edge"),
            ("firefox", "Firefox"),
            ("brave", "Brave"),
            ("opera", "Opera"),
            ("prisma", "Prisma"),
            ("internet explorer", "IE"),
            ("safari", "Safari"),
        };

        foreach (var (match, shortName) in candidates)
        {
            if (displayName.Contains(match, StringComparison.OrdinalIgnoreCase))
            {
                return shortName;
            }
        }

        var trimmed = displayName.Trim();
        var words = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 1)
        {
            return words[^1];
        }

        return trimmed;
    }

}

