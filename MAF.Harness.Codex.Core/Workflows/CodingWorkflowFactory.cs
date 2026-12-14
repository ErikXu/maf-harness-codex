// （第 8 章：多智能体工作流编排）

using MAF.Harness.Codex.Core.Middleware;
using MAF.Harness.Codex.Core.Tools;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace MAF.Harness.Codex.Core.Workflows;

public static class CodingWorkflowFactory
{
    public static Workflow Create(IChatClient chatClient, WorkspaceTools workspaceTools, AITool runCommandTool)
    {
        AITool[] readOnlyTools =
        [
            AIFunctionFactory.Create(workspaceTools.ListFiles),
            AIFunctionFactory.Create(workspaceTools.ReadFile)
        ];

        AITool[] fullTools =
        [
            AIFunctionFactory.Create(workspaceTools.ListFiles),
            AIFunctionFactory.Create(workspaceTools.ReadFile),
            AIFunctionFactory.Create(workspaceTools.WriteFile),
            runCommandTool
        ];

        AIAgent planner = chatClient.AsAIAgent(
            name: "Planner",
            instructions: """
                你是架构规划师。请先查看工作区现有文件，分析用户需求，
                输出清晰、可执行的分步开发计划（包含文件路径和验证方式）。不要直接编写代码。
                """,
            tools: readOnlyTools);

        AIAgent coder = chatClient
            .AsAIAgent(
                name: "Coder",
                instructions: """
                    你是高级开发工程师。请严格根据规划师的计划或审查者的修改意见编写代码，
                    使用 WriteFile 写入文件，并调用 RunCommand 运行验证。完成后汇报执行结果。
                    """,
                tools: fullTools)
            .AsBuilder()
            .Use(HarnessGovernanceMiddleware.PolicyEnforcedMiddlewareAsync)
            .Build();

        AIAgent reviewer = chatClient.AsAIAgent(
            name: "Reviewer",
            instructions: """
                你是代码审查员。请使用 ReadFile 检查 Coder 刚刚编写的代码是否完整、无明显 Bug 且符合需求。
                - 如果完全合格，请在回复末尾明确输出单词：APPROVED
                - 如果存在缺陷，请列出具体问题并给出修复建议（不要输出 APPROVED）。
                """,
            tools: readOnlyTools);

        int retryCount = 0;
        const int maxRetries = 3;

        return new WorkflowBuilder(planner)
            .AddEdge(planner, coder)
            .AddEdge(coder, reviewer)
            .AddSwitch(reviewer, switchBuilder => switchBuilder
                .AddCase<ChatMessage>(
                    msg => !IsApproved(msg) && Interlocked.Increment(ref retryCount) <= maxRetries,
                    coder)
                .WithDefault(new WorkflowOutputExecutor())
            )
            .Build();
    }

    public static AITool CreateTeamTool(IChatClient chatClient, WorkspaceTools workspaceTools, AITool runCommandTool)
    {
        Workflow codingWorkflow = Create(chatClient, workspaceTools, runCommandTool);

        AIAgent teamAgent = codingWorkflow.AsAIAgent(
            name: "SoftwareEngineeringTeam",
            description: "由规划师、开发工程师和代码审查员组成的全栈开发团队。");

        return teamAgent.AsAIFunction(new AIFunctionFactoryOptions
        {
            Name = "DelegateToDevTeam",
            Description = """
                当用户提出需要编写完整功能模块、重构多文件代码、实现复杂算法或需要经过严格规划与代码审查的工程任务时，调用此工具将任务委派给开发团队。
                参数 query 应包含完整的任务目标、技术要求与验收标准。
                注意：简单的文件读取、列目录或单条命令查询无需调用此工具。
                """
        });
    }

    private static bool IsApproved(ChatMessage? message)
        => message?.Text?.Contains("APPROVED", StringComparison.OrdinalIgnoreCase) == true;
}

internal sealed class WorkflowOutputExecutor() : Executor<ChatMessage, string>("OutputNode")
{
    public override ValueTask<string> HandleAsync(
        ChatMessage message,
        IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(message.Text ?? "工作流执行完成。");
    }
}
