// （第 5 章：工具层）

using System.ComponentModel;
using System.Diagnostics;

namespace MAF.Harness.Codex.Core.Tools;

public class WorkspaceTools
{
    private readonly string _workDir;

    public WorkspaceTools(string workDir)
    {
        _workDir = Path.GetFullPath(workDir);
        Directory.CreateDirectory(_workDir);
    }

    [Description("列出工作区目录下的所有文件")]
    public string ListFiles()
    {
        var files = Directory.GetFiles(_workDir, "*", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}.checkpoints{Path.DirectorySeparatorChar}"))
            .Select(f => Path.GetRelativePath(_workDir, f));
        return files.Any() ? string.Join("\n", files) : "工作区为空";
    }

    [Description("读取工作区内指定相对路径的文件内容")]
    public string ReadFile([Description("文件相对路径，例如 Program.cs")] string relativePath)
    {
        var fullPath = ResolveSafePath(relativePath);
        if (!File.Exists(fullPath)) return $"错误：文件 {relativePath} 不存在。";
        return File.ReadAllText(fullPath);
    }

    [Description("向工作区内指定相对路径写入文件内容（若文件存在则覆盖）")]
    public string WriteFile(
        [Description("文件相对路径")] string relativePath,
        [Description("要写入的完整文本内容")] string content)
    {
        var fullPath = ResolveSafePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);
        return $"成功写入文件：{relativePath}";
    }

    [Description("在工作区目录下直接执行一条终端命令并返回输出（用于本地/测试兜底）")]
    public async Task<string> RunCommand([Description("要执行的 Shell 命令")] string command)
    {
        var isWindows = OperatingSystem.IsWindows();
        var psi = new ProcessStartInfo
        {
            FileName = isWindows ? "cmd.exe" : "/bin/bash",
            Arguments = isWindows ? $"/c {command}" : $"-c \"{command.Replace("\"", "\\\"")}\"",
            WorkingDirectory = _workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi)!;
        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        return $"[ExitCode: {process.ExitCode}]\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}";
    }

    private string ResolveSafePath(string relativePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_workDir, relativePath));
        if (!fullPath.StartsWith(_workDir, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("禁止访问工作区以外的路径！");
        return fullPath;
    }
}
