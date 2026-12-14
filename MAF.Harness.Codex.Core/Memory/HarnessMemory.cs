// （第 6 章：记忆与上下文子系统）

using System.ComponentModel;

namespace MAF.Harness.Codex.Core.Memory;

public class HarnessMemory
{
    private readonly string _memoryFilePath;

    public HarnessMemory(string workDir)
    {
        _memoryFilePath = Path.Combine(Path.GetFullPath(workDir), "MEMORY.md");
        if (!File.Exists(_memoryFilePath))
        {
            File.WriteAllText(_memoryFilePath, "# 项目长期记忆 (MEMORY.md)\n- 工作区初始化完成。\n");
        }
    }

    public string LoadMemoryContext() => File.ReadAllText(_memoryFilePath);

    [Description("将重要的项目约定、架构决策或用户偏好写入长期记忆文件中")]
    public string SaveMemory([Description("要记住的简短事实或规则")] string fact)
    {
        var entry = $"- [{DateTime.Now:yyyy-MM-dd HH:mm}] {fact}{Environment.NewLine}";
        File.AppendAllText(_memoryFilePath, entry);
        return "已成功写入长期记忆。";
    }
}
