# LinkPilot

LinkPilot is a .NET CLI that routes incoming URLs to the browser you prefer based on simple matching rules. The tool can also register itself as a Windows browser so it can act as the system default.

## Architecture
- **Core** - Domain contracts and services for browsers, rules, and routing decisions.
- **Infrastructure** - Windows registry integration plus JSON-backed manifest and rule stores.
- **Presentation** - CLI host that parses commands and delegates to the core services.

## Build
```
dotnet build
```

## Running & Commands
Invoke the CLI with either a URL (to launch it) or one of the management commands below:

| Command | Description |
| --- | --- |
| `<url>` | Launch the resolved browser for the provided address. |
| `-scan` | Refresh `browser.json` from Windows' registered browsers (Windows only). |
| `-list-browsers` | List cached browsers and the current fallback. |
| `-add <match> <browser>` | Add or update a routing rule. |
| `-list-rules` | Show numbered routing rules. |
| `-remove-rule <number>` | Delete the specified rule. |
| `-default <browser>` | Set the fallback browser when no rule matches. |
| `-register` / `-unregister` | Register or remove LinkPilot as a Windows browser. |
| `-register-default` | Ensure LinkPilot is registered and open the Windows default-apps UI. |

Examples:
```
dotnet run -- microsoft.com
dotnet run -- -scan
dotnet run -- -add microsoft.com Edge
```

## Data Files
- `browser.json` - Browser catalog captured from the last scan.
- `rules.json` - Routing rules plus the default browser configuration.
Both files live next to the built executable (`AppContext.BaseDirectory`).

## Platform Notes
- Scanning and registration commands are Windows-only because they rely on the registry.
- When LinkPilot is launched by Windows it runs without a console window; when executed from a terminal it automatically attaches to the caller's console for log output.

