// （第 12 章：声明式策略引擎）

using System.Text.RegularExpressions;

namespace MAF.Harness.Codex.Core.Security;

public enum PolicyDecision
{
    Allow,
    Prompt,
    Forbidden
}

public record PolicyRule(
    string ToolPattern,
    string? ArgumentRegex,
    PolicyDecision Decision,
    string Reason
);

public sealed class ExecPolicyEngine
{
    private readonly List<PolicyRule> _rules =
    [
        new("RunCommand", @"\b(rm\s+-rf|mkfs|dd\s+if=|shutdown|reboot|chmod\s+777|curl\s+.*\|\s*sh)\b",
            PolicyDecision.Forbidden, "命中高危系统破坏/远程代码执行黑名单"),

        new("ReadFile|WriteFile", @"(\.env|\.ssh|id_rsa|appsettings\.Production\.json)",
            PolicyDecision.Forbidden, "禁止访问敏感凭据与密钥文件"),

        new("ListFiles|ReadFile", null,
            PolicyDecision.Allow, "只读操作默认安全放行"),

        new("RunCommand", @"^(dotnet\s+(build|test|run)|git\s+(status|diff|log)|ls|dir|python\s+[\w\-\.]+\.py)$",
            PolicyDecision.Allow, "常规编译/测试与只读命令白名单放行"),

        new("WriteFile|RunCommand", null,
            PolicyDecision.Prompt, "未命中白名单的变更操作，需人工审批")
    ];

    public (PolicyDecision Decision, string Reason) Evaluate(string toolName, string serializedArgs)
    {
        foreach (var rule in _rules)
        {
            if (!Regex.IsMatch(toolName, $"^({rule.ToolPattern})$", RegexOptions.IgnoreCase))
                continue;

            if (string.IsNullOrEmpty(rule.ArgumentRegex) ||
                Regex.IsMatch(serializedArgs, rule.ArgumentRegex, RegexOptions.IgnoreCase))
            {
                return (rule.Decision, rule.Reason);
            }
        }

        return (PolicyDecision.Prompt, "默认安全策略要求确认");
    }
}
