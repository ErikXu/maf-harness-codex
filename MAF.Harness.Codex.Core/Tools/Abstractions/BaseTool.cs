using System.Text.Json;
using Microsoft.Extensions.AI;

namespace MAF.Harness.Codex.Core.Tools.Abstractions;

// 1. 進度回報模型 (對應 ToolProgress)
public record ToolProgress(int Step, int TotalSteps, string CurrentStatus, double? EstimatedSecondsRemaining = null)
{
    public double Percentage => TotalSteps > 0 ? (double)Step / TotalSteps * 100 : 0;
}

// 2. 非泛型基礎介面 (方便放入同一個 Registry 集合中管理)
public interface IHarnessTool
{
    string Name { get; }
    string Description { get; }
    bool SupportsStreaming => false;
    
    bool CheckPermissions(ToolExecutionContext context);
    Task<ToolProgress?> GetProgressAsync() => Task.FromResult<ToolProgress?>(null);
    
    // 核心橋接方法：將強型別工具轉為 MAF 可識別的 AIFunction
    AIFunction AsAIFunction(ToolExecutionContext context);
}

// 3. 泛型工具基類 (参考 Claude Code 的 Tool<Input, Output, Progress> 設計)
public abstract class BaseTool<TInput, TOutput> : IHarnessTool where TInput : notnull
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    public virtual bool SupportsStreaming => false;

    public abstract Task<TOutput> CallAsync(TInput input, CancellationToken ct = default);

    public virtual bool CheckPermissions(ToolExecutionContext context) => true;

    public virtual Task<ToolProgress?> GetProgressAsync() => Task.FromResult<ToolProgress?>(null);

    public virtual async IAsyncEnumerable<TOutput> StreamOutputAsync(TInput input)
    {
        yield return await CallAsync(input);
    }

    // 自動利用 Microsoft.Extensions.AI 的 AIFunctionFactory 生成 JSON Schema 並綁定執行邏輯
    public AIFunction AsAIFunction(ToolExecutionContext context)
    {
        return AIFunctionFactory.Create(
            async (TInput input, CancellationToken ct) =>
            {
                if (!CheckPermissions(context))
                {
                    throw new UnauthorizedAccessException($"Permission denied for tool: {Name}");
                }
                return await CallAsync(input, ct);
            },
            name: Name,
            description: Description
        );
    }
}
