using System.Collections.Generic;

namespace LinkPilot.Core.Rules;

public sealed class RulesConfig
{
    public string? DefaultBrowser { get; set; }
    public List<BrowserRule> Rules { get; set; } = new();
}

