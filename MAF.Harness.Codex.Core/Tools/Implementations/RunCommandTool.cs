using System.ComponentModel;
using System.Diagnostics;
using MAF.Harness.Codex.Core.Security;
using MAF.Harness.Codex.Core.Tools.Abstractions;

namespace MAF.Harness.Codex.Core.Tools.Implementations;

public enum CommandExecutionMode
{
    Local,          // 直接在本地 workDir 目录下执行
    DockerSandbox   // 在无外网、资源受限的 Docker 容器沙箱中执行
}

public record RunCommandInput(
    [property: Description("要执行的 Shell 命令")] string Command
);

public record RunCommandOutput(bool Success, string Output, int ExitCode);

public class RunCommandTool : BaseTool<RunCommandInput, RunCommandOutput>
{
    private readonly string _workspaceRoot;
    private readonly CommandExecutionMode _mode;
    private readonly DockerSandboxExecutor? _sandboxExecutor;

    public override string Name => "run_command";
    public override string Description => "在工作区本地环境或 Docker 隔离沙箱中执行终端命令";

    public RunCommandTool(
        string workspaceRoot,
        CommandExecutionMode mode = CommandExecutionMode.Local,
        DockerSandboxExecutor? sandboxExecutor = null)
    {
        _workspaceRoot = Path.GetFullPath(workspaceRoot);
        _mode = mode;
        _sandboxExecutor = sandboxExecutor;

        if (_mode == CommandExecutionMode.DockerSandbox && _sandboxExecutor is null)
        {
            throw new ArgumentNullException(nameof(sandboxExecutor), "启用 DockerSandbox 模式时必须提供 DockerSandboxExecutor 实例");
        }
    }

    public override async Task<RunCommandOutput> CallAsync(RunCommandInput input, CancellationToken ct = default)
    {
        if (_mode == CommandExecutionMode.DockerSandbox)
        {
            var sandboxOutput = await _sandboxExecutor!.RunSandboxedCommand(input.Command);
            return new RunCommandOutput(true, sandboxOutput, 0);
        }

        return await RunLocalCommandAsync(input.Command, ct);
    }

    private async Task<RunCommandOutput> RunLocalCommandAsync(string command, CancellationToken ct)
    {
        Directory.CreateDirectory(_workspaceRoot);

        var isWindows = OperatingSystem.IsWindows();
        var psi = new ProcessStartInfo
        {
            FileName = isWindows ? "cmd.exe" : "/bin/bash",
            WorkingDirectory = _workspaceRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        if (isWindows)
        {
            psi.ArgumentList.Add("/c");
            psi.ArgumentList.Add(command);
        }
        else
        {
            psi.ArgumentList.Add("-c");
            psi.ArgumentList.Add(command);
        }

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("无法启动本地命令进程");

        var stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = process.StandardError.ReadToEndAsync(ct);

        await process.WaitForExitAsync(ct);

        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        var combined = string.IsNullOrWhiteSpace(stderr)
            ? stdout
            : $"{stdout}\n[STDERR]\n{stderr}".Trim();

        return new RunCommandOutput(process.ExitCode == 0, combined, process.ExitCode);
    }
}
