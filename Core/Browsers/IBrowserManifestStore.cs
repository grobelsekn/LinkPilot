using System.Collections.Generic;

namespace LinkPilot.Core.Browsers;

public interface IBrowserManifestStore
{
    Dictionary<string, string> Load();
    void Save(Dictionary<string, string> manifest);
}

