namespace MAF.Harness.Codex.Core.Tools.Abstractions;

public record ToolExecutionContext(
    string WorkspaceRoot,
    string AgentId = "coordinator",
    bool IsAdmin = false
);
