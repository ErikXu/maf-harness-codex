// （第 7 章：输出治理中间件）

using System.Diagnostics;
using MAF.Harness.Codex.Core.Security;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace MAF.Harness.Codex.Core.Middleware;

public static class HarnessGovernanceMiddleware
{
    private static readonly ExecPolicyEngine PolicyEngine = new();

    public static async ValueTask<object?> PolicyEnforcedMiddlewareAsync(
        AIAgent agent,
        FunctionInvocationContext context,
        Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next,
        CancellationToken cancellationToken)
    {
        var funcName = context.Function.Name;
        var primaryArg = context.Arguments.Values.FirstOrDefault()?.ToString() ?? string.Empty;

        var (decision, reason) = PolicyEngine.Evaluate(funcName, primaryArg);

        switch (decision)
        {
            case PolicyDecision.Forbidden:
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[Policy BLOCKED] {funcName}({primaryArg}) -> 原因: {reason}");
                Console.ResetColor();
                return $"安全策略已拒绝执行该操作（{reason}）。请严格遵守安全规范，更换其他合法方案。";

            case PolicyDecision.Prompt:
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"\n[Policy PROMPT] {funcName}({primaryArg}) | 触发原因: {reason}");
                Console.Write("是否授权本次执行？(y/n): ");
                Console.ResetColor();

                var confirm = Console.ReadLine()?.Trim().ToLowerInvariant();
                if (confirm is not ("y" or "yes"))
                {
                    return $"用户拒绝授权执行 {funcName}，请调整方案。";
                }
                break;

            case PolicyDecision.Allow:
                break;
        }

        var sw = Stopwatch.StartNew();
        var result = await next(context, cancellationToken);
        sw.Stop();

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"[Audit] {funcName} [{decision}] 耗时: {sw.ElapsedMilliseconds}ms");
        Console.ResetColor();

        return result;
    }
}
