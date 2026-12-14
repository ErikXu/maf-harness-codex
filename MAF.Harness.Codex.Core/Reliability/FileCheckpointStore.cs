// （第 11 章：检查点持久化恢复）

using System.Text.Json;
using Microsoft.Agents.AI;

namespace MAF.Harness.Codex.Core.Reliability;

public sealed class FileCheckpointStore
{
    private readonly string _checkpointDir;

    public FileCheckpointStore(string workDir)
    {
        _checkpointDir = Path.Combine(Path.GetFullPath(workDir), ".checkpoints");
        Directory.CreateDirectory(_checkpointDir);
    }

    public async Task SaveCheckpointAsync(
        AIAgent agent,
        AgentSession session,
        string checkpointName = "latest",
        CancellationToken cancellationToken = default)
    {
        JsonElement serializedState = await agent.SerializeSessionAsync(session, cancellationToken: cancellationToken);
        var filePath = GetPath(checkpointName);
        await File.WriteAllTextAsync(filePath, serializedState.GetRawText(), cancellationToken);
    }

    public async Task<(AgentSession Session, bool IsRestored)> RestoreOrCreateAsync(
        AIAgent agent,
        string checkpointName = "latest",
        CancellationToken cancellationToken = default)
    {
        var filePath = GetPath(checkpointName);
        if (!File.Exists(filePath))
        {
            return (await agent.CreateSessionAsync(cancellationToken), false);
        }

        var json = await File.ReadAllTextAsync(filePath, cancellationToken);
        using var doc = JsonDocument.Parse(json);
        var restoredSession = await agent.DeserializeSessionAsync(doc.RootElement.Clone(), cancellationToken: cancellationToken);
        return (restoredSession, true);
    }

    private string GetPath(string name) => Path.Combine(_checkpointDir, $"{name}.json");
}
