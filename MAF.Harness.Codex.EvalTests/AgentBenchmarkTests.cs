using System.ClientModel;
using MAF.Harness.Codex.Core.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;
using Xunit;
using Xunit.Abstractions;

namespace MAF.Harness.Codex.EvalTests;

public class AgentBenchmarkTests : IDisposable
{
    private readonly string _tempWorkDir;
    private readonly IChatClient _chatClient;
    private readonly ITestOutputHelper _output;

    public AgentBenchmarkTests(ITestOutputHelper output)
    {
        DotNetEnv.Env.TraversePath().Load();
        _output = output;
        _tempWorkDir = Path.Combine(Path.GetTempPath(), $"harness_eval_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempWorkDir);

        var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "test-key";
        var endpoint = Environment.GetEnvironmentVariable("OPENAI_ENDPOINT") ?? "https://openai.com";
        var model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-4o-mini";

        _chatClient = new OpenAIClient(
                new ApiKeyCredential(apiKey),
                new OpenAIClientOptions { Endpoint = new Uri(endpoint) })
            .GetChatClient(model)
            .AsIChatClient();
    }

    [Fact]
    public async Task Task01_CreateAndRunScript_Should_FollowExpectedTrajectory_And_PassJudge()
    {
        var calledTools = new List<string>();
        var workspaceTools = new WorkspaceTools(_tempWorkDir);

        AITool[] tools =
        [
            AIFunctionFactory.Create(workspaceTools.ListFiles),
            AIFunctionFactory.Create(workspaceTools.ReadFile),
            AIFunctionFactory.Create(workspaceTools.WriteFile),
            AIFunctionFactory.Create(workspaceTools.RunCommand)
        ];

        AIAgent agent = _chatClient
            .AsAIAgent(
                name: "EvalHarness",
                instructions: "你是工程智能体，完成编码任务后必须运行代码验证正确性。",
                tools: tools)
            .AsBuilder()
            .Use(async (ag, ctx, next, ct) =>
            {
                calledTools.Add(ctx.Function.Name);
                return await next(ctx, ct);
            })
            .Build();

        var prompt = "在工作区编写一个 calc.py，计算 1 到 100 的偶数和并打印结果，然后运行它验证输出。";
        var session = await agent.CreateSessionAsync();
        var response = await agent.RunAsync(prompt, session);

        _output.WriteLine($"[Trajectory] 工具调用序列: {string.Join(" -> ", calledTools)}");
        _output.WriteLine($"[Final Output] {response.Text}");

        Assert.Contains("WriteFile", calledTools);
        Assert.Contains("RunCommand", calledTools);
        Assert.True(File.Exists(Path.Combine(_tempWorkDir, "calc.py")), "未生成目标文件 calc.py");
        Assert.Contains("2550", response.Text);

        var codeContent = await File.ReadAllTextAsync(Path.Combine(_tempWorkDir, "calc.py"));
        var judgeScore = await EvaluateWithLlmJudgeAsync(prompt, codeContent, response.Text!);
        _output.WriteLine($"[LLM Judge Score] {judgeScore}/5");
        Assert.True(judgeScore >= 4, $"代码质量或回复评分过低: {judgeScore}/5");
    }

    private async Task<int> EvaluateWithLlmJudgeAsync(string task, string generatedCode, string agentSummary)
    {
        var judgePrompt = $"""
            你是严格的代码与智能体行为评估专家。请根据以下信息对任务完成质量打分（1到5的整数）：
            【用户任务】: {task}
            【生成代码】:
            {generatedCode}
            【智能体总结】: {agentSummary}

            评分标准：5分=代码规范正确且完整验证；3分=功能基本实现但缺少验证或不够规范；1分=错误或未完成。
            仅输出一个数字（1-5），不要输出任何解释。
            """;

        var result = await _chatClient.GetResponseAsync(judgePrompt);
        return int.TryParse(result.Text?.Trim(), out var score) ? score : 0;
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempWorkDir))
            Directory.Delete(_tempWorkDir, recursive: true);
    }
}
