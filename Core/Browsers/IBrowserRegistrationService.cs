namespace LinkPilot.Core.Browsers;

public interface IBrowserRegistrationService
{
    bool IsRegistered();
    void RegisterBrowser(string executablePath, string displayName = "LinkPilot");
    void UnregisterBrowser();
    void SetAsDefaultBrowser();
}

