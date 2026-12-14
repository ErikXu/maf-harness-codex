using Microsoft.Extensions.AI;
using MAF.Harness.Codex.Core.Tools.Abstractions;

namespace MAF.Harness.Codex.Core.Tools;

public enum ToolStrategy { Allow, Deny, RequireApproval }

public class ToolRegistry
{
    private readonly Dictionary<string, IHarnessTool> _tools = new();
    private readonly Dictionary<string, ToolStrategy> _policies = new();

    public void Register(IHarnessTool tool, ToolStrategy defaultStrategy = ToolStrategy.Allow)
    {
        _tools[tool.Name] = tool;
        _policies[tool.Name] = defaultStrategy;
    }

    public IHarnessTool? Get(string name) => _tools.GetValueOrDefault(name);

    public void SetPolicy(string toolName, ToolStrategy strategy) => _policies[toolName] = strategy;

    // 匯出所有允許使用的工具，轉換為 MAF 所需的 IList<AITool>
    public IList<AITool> GetAvailableAITools(ToolExecutionContext context)
    {
        var aiTools = new List<AITool>();
        foreach (var (name, tool) in _tools)
        {
            var strategy = _policies.GetValueOrDefault(name, ToolStrategy.Allow);
            if (strategy == ToolStrategy.Deny) continue;

            // 若策略為 RequireApproval，可在此處包裹一層審批 Decorator
            aiTools.Add(tool.AsAIFunction(context));
        }
        return aiTools;
    }

    public IList<AITool> GetAvailableAITools(ToolExecutionContext context, IEnumerable<string> allowedToolNames)
    {
        var allowSet = new HashSet<string>(allowedToolNames, StringComparer.OrdinalIgnoreCase);
        var aiTools = new List<AITool>();

        foreach (var (name, tool) in _tools)
        {
            if (!allowSet.Contains(name)) continue;

            var strategy = _policies.GetValueOrDefault(name, ToolStrategy.Allow);
            if (strategy == ToolStrategy.Deny) continue;

            aiTools.Add(tool.AsAIFunction(context));
        }

        return aiTools;
    }
}
