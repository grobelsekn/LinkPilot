namespace LinkPilot.Core.Rules;

public interface IRuleStore
{
    RulesConfig Load();
    void Save(RulesConfig config);
}

