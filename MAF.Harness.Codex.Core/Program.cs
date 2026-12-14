using System.ClientModel;
using DotNetEnv;
using MAF.Harness.Codex.Core.Mcp;
using MAF.Harness.Codex.Core.Memory;
using MAF.Harness.Codex.Core.Middleware;
using MAF.Harness.Codex.Core.Observability;
using MAF.Harness.Codex.Core.Reliability;
using MAF.Harness.Codex.Core.Security;
using MAF.Harness.Codex.Core.Workflows;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;
using MAF.Harness.Codex.Core.Tools;
using MAF.Harness.Codex.Core.Tools.Abstractions;
using MAF.Harness.Codex.Core.Tools.Implementations;

Env.TraversePath().Load();

var otlpUrl = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");
var (tracerProvider, meterProvider) = HarnessTelemetry.Initialize(otlpUrl);
using var _t = tracerProvider;
using var _m = meterProvider;

var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY")
             ?? throw new InvalidOperationException("请先设置环境变量 OPENAI_API_KEY");
var endpoint = Environment.GetEnvironmentVariable("OPENAI_ENDPOINT") ?? "https://openai.com";
var modelName = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-4o-mini";

IChatClient chatClient = new OpenAIClient(
        new ApiKeyCredential(apiKey),
        new OpenAIClientOptions { Endpoint = new Uri(endpoint) })
    .GetChatClient(modelName)
    .AsIChatClient()
    .AsBuilder()
    .UseOpenTelemetry(sourceName: HarnessTelemetry.SourceName, configure: opt => opt.EnableSensitiveData = true)
    .Build();

const string workDir = "./workspace";

var harnessMemory = new HarnessMemory(workDir);
var checkpointStore = new FileCheckpointStore(workDir);

var useDocker = false;
var runCommandTool = useDocker
    ? new RunCommandTool(workDir, CommandExecutionMode.DockerSandbox, new DockerSandboxExecutor(workDir))
    : new RunCommandTool(workDir, CommandExecutionMode.Local);

var registry = new ToolRegistry();
registry.Register(new ListFilesTool(workDir), ToolStrategy.Allow);
registry.Register(new ReadFileTool(workDir), ToolStrategy.Allow);
registry.Register(new WriteFileTool(workDir), ToolStrategy.Allow);
registry.Register(runCommandTool, ToolStrategy.RequireApproval);

await using var mcpManager = new McpServerManager();
var mcpTools = await mcpManager.LoadToolsFromConfigAsync("mcp.json");

var toolContext = new ToolExecutionContext(workDir);
var devTeamTool = CodingWorkflowFactory.CreateTeamTool(chatClient, registry, toolContext);

AITool[] coordinatorTools = [.. registry.GetAvailableAITools(toolContext), AIFunctionFactory.Create(harnessMemory.SaveMemory), devTeamTool, .. mcpTools];

AIAgent harnessAgent = chatClient
    .AsAIAgent(
        name: "MAF.Harness.Codex",
        instructions: $"""
            你是 MAF.Harness.Codex 工程总控智能体（Coordinator）。
            请根据任务复杂度自主决策执行策略：
            1. 【轻量任务】如查看目录、读取单个文件、记录记忆或解答问题，直接调用基础工具处理。
            2. 【复杂开发任务】如编写新程序、多文件开发、修复复杂 Bug 或需要严谨设计与审查的编码任务，必须调用 `DelegateToDevTeam` 工具交由开发团队完成。
            3. 当用户提出明确的项目规范或偏好时，主动调用 `SaveMemory` 记录。

            【当前已加载的长期记忆】：
            {harnessMemory.LoadMemoryContext()}
            """,
        tools: coordinatorTools)
    .AsBuilder()
    .UseOpenTelemetry(sourceName: HarnessTelemetry.SourceName)
    .Use(HarnessGovernanceMiddleware.PolicyEnforcedMiddlewareAsync)
    .Build();

var (session, isRestored) = await checkpointStore.RestoreOrCreateAsync(harnessAgent);
int turnCount = 0;

Console.WriteLine(isRestored
    ? "=== [Checkpoint] 已从历史断点恢复会话！命令: /compact 压缩上下文 | /reset 重置会话 | exit 退出 ==="
    : "=== MAF.Harness.Codex 已启动！命令: /compact 压缩上下文 | /reset 重置会话 | exit 退出 ===");

while (true)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.Write("\nUser > ");
    Console.ResetColor();

    var input = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(input)) continue;
    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase)) break;

    if (input.Equals("/reset", StringComparison.OrdinalIgnoreCase))
    {
        session = await harnessAgent.CreateSessionAsync();
        await checkpointStore.SaveCheckpointAsync(harnessAgent, session);
        turnCount = 0;
        Console.WriteLine("[Checkpoint] 已重置并保存全新会话快照。");
        continue;
    }

    if (input.Equals("/compact", StringComparison.OrdinalIgnoreCase) || turnCount >= 10)
    {
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine("[Context Compact] 正在摘要当前会话并重置上下文窗口...");
        var summaryResponse = await harnessAgent.RunAsync("请用简短的要点总结我们目前为止完成的工作和关键上下文。", session);

        session = await harnessAgent.CreateSessionAsync();
        await harnessAgent.RunAsync($"这是之前对话的压缩摘要，请知悉并无需回复：\n{summaryResponse.Text}", session);
        await checkpointStore.SaveCheckpointAsync(harnessAgent, session);
        turnCount = 0;
        Console.WriteLine("[Context Compact] 上下文压缩完成。");
        Console.ResetColor();
        if (input.Equals("/compact", StringComparison.OrdinalIgnoreCase)) continue;
    }

    try
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write("Agent > ");
        Console.ResetColor();

        await foreach (var update in harnessAgent.RunStreamingAsync(input, session))
        {
            if (!string.IsNullOrEmpty(update.Text))
            {
                Console.Write(update.Text);
            }
        }
        Console.WriteLine();
        turnCount++;

        await checkpointStore.SaveCheckpointAsync(harnessAgent, session);
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"\n[Fault Recovery] 执行异常: {ex.Message}，正在回滚至上一个健康检查点...");
        (session, _) = await checkpointStore.RestoreOrCreateAsync(harnessAgent);
        Console.ResetColor();
    }
}
