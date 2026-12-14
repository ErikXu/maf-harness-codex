using System.ComponentModel;
using MAF.Harness.Codex.Core.Tools.Abstractions;

namespace MAF.Harness.Codex.Core.Tools.Implementations;

public record WriteFileInput(
    [property: Description("相对于 workspace 的目标文件路径")] string RelativePath,
    [property: Description("要写入的完整文件内容")] string Content
);

public record WriteFileOutput(bool Success, string RelativePath, long BytesWritten);

public class WriteFileTool(string workspaceRoot) : BaseTool<WriteFileInput, WriteFileOutput>
{
    public override string Name => "write_file";
    public override string Description => "在工作区内创建或覆写指定文件的内容";

    public override async Task<WriteFileOutput> CallAsync(WriteFileInput input, CancellationToken ct = default)
    {
        var fullRoot = Path.GetFullPath(workspaceRoot);
        var fullPath = Path.GetFullPath(Path.Combine(fullRoot, input.RelativePath));

        if (!fullPath.StartsWith(fullRoot))
            throw new UnauthorizedAccessException("禁止访问工作区以外的路径");

        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(fullPath, input.Content, ct);
        return new WriteFileOutput(true, input.RelativePath, new FileInfo(fullPath).Length);
    }
}
