using LinkPilot.Core.Browsers;
using LinkPilot.Core.Routing;
using LinkPilot.Core.Rules;
using LinkPilot.Infrastructure.Browsers;
using LinkPilot.Infrastructure.Storage;
using LinkPilot.Presentation.Cli;

if (ShouldAttachConsole(args))
{
    ConsoleManager.TryAttachToParentConsole();
}

var baseDirectory = AppContext.BaseDirectory;
var manifestStore = new JsonBrowserManifestStore(baseDirectory);
var ruleStore = new JsonRuleStore(baseDirectory);
var registryService = new RegistryBrowserService();
var browserCatalog = new BrowserCatalogService(registryService, manifestStore);
var routingService = new RoutingService();
var cli = new CliApplication(browserCatalog, manifestStore, ruleStore, routingService, registryService);

cli.Execute(args);

static bool ShouldAttachConsole(string[] arguments)
    => arguments.Length > 0 && arguments[0].StartsWith("-", StringComparison.OrdinalIgnoreCase);


