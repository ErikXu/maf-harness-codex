using System.ComponentModel;
using MAF.Harness.Codex.Core.Tools.Abstractions;

namespace MAF.Harness.Codex.Core.Tools.Implementations;

public record ListFilesInput(
    [property: Description("相对于 workspace 的子目录路径，默认为根目录 '.'")] string SubPath = "."
);

public record ListFilesOutput(bool Success, string[] Files);

public class ListFilesTool(string workspaceRoot) : BaseTool<ListFilesInput, ListFilesOutput>
{
    public override string Name => "list_files";
    public override string Description => "列出工作区内指定目录下的所有文件";

    public override Task<ListFilesOutput> CallAsync(ListFilesInput input, CancellationToken ct = default)
    {
        var fullRoot = Path.GetFullPath(workspaceRoot);
        var targetDir = Path.GetFullPath(Path.Combine(fullRoot, input.SubPath));

        if (!targetDir.StartsWith(fullRoot))
            throw new UnauthorizedAccessException("禁止访问工作区以外的目录");

        if (!Directory.Exists(targetDir))
            return Task.FromResult(new ListFilesOutput(true, []));

        var files = Directory.GetFiles(targetDir, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(fullRoot, f))
            .ToArray();

        return Task.FromResult(new ListFilesOutput(true, files));
    }
}
