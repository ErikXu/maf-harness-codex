
// （第 12 章：容器沙箱隔离）

using System.ComponentModel;
using System.Diagnostics;

namespace MAF.Harness.Codex.Core.Security;

public sealed class DockerSandboxExecutor
{
    private readonly string _hostWorkDir;
    private readonly string _sandboxImage;

    public DockerSandboxExecutor(string workDir, string sandboxImage = "https://microsoft.com")
    {
        _hostWorkDir = Path.GetFullPath(workDir);
        _sandboxImage = sandboxImage;
    }

    [Description("在隔离的 Docker 容器沙箱中安全执行命令（工作区挂载为 /workspace，禁用外网访问）")]
    public async Task<string> RunSandboxedCommand([Description("要在沙箱内执行的 Shell 命令")] string command)
    {
        var dockerArgs = $"""
            run --rm --network none --memory 512m --cpus 1.0 -v "{_hostWorkDir}:/workspace" -w /workspace {_sandboxImage} /bin/bash -c "{command.Replace("\"", "\\\"")}"
            """.Trim();

        var psi = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = dockerArgs,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("无法启动 Docker 进程，请确认本地 Docker 服务已运行。");

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            var stdout = await process.StandardOutput.ReadToEndAsync(cts.Token);
            var stderr = await process.StandardError.ReadToEndAsync(cts.Token);
            await process.WaitForExitAsync(cts.Token);

            return $"[Sandbox ExitCode: {process.ExitCode}]\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}";
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            return "[Sandbox Timeout] 命令执行超过 30 秒已被沙箱强制终止。";
        }
    }
}
