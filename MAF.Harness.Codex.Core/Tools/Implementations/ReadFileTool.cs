using System.ComponentModel;
using MAF.Harness.Codex.Core.Tools.Abstractions;

namespace MAF.Harness.Codex.Core.Tools.Implementations;

public record ReadFileInput(
    [property: Description("相对于 workspace 的文件路径")] string RelativePath
);

public record ReadFileOutput(bool Success, string Content, long SizeBytes);

public class ReadFileTool(string workspaceRoot) : BaseTool<ReadFileInput, ReadFileOutput>
{
    public override string Name => "read_file";
    public override string Description => "读取工作区内指定文件的内容";

    public override async Task<ReadFileOutput> CallAsync(ReadFileInput input, CancellationToken ct = default)
    {
        var fullRoot = Path.GetFullPath(workspaceRoot);
        var fullPath = Path.GetFullPath(Path.Combine(fullRoot, input.RelativePath));

        if (!fullPath.StartsWith(fullRoot))
            throw new UnauthorizedAccessException("禁止访问工作区以外的路径");

        var content = await File.ReadAllTextAsync(fullPath, ct);
        return new ReadFileOutput(true, content, new FileInfo(fullPath).Length);
    }
}
