// （第 9 章：MCP 生态集成）

using System.Text.Json;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;

namespace MAF.Harness.Codex.Core.Mcp;

public record McpConfigRoot(Dictionary<string, McpServerEntry> McpServers);

public record McpServerEntry(
    string? Command = null,
    string[]? Arguments = null,
    Dictionary<string, string>? Env = null,
    string? Url = null,
    Dictionary<string, string>? Headers = null,
    string[]? AllowedTools = null
);

public sealed class McpServerManager : IAsyncDisposable
{
    private readonly List<IMcpClient> _clients = [];

    public async Task<IReadOnlyList<AITool>> LoadToolsFromConfigAsync(
        string configPath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(configPath)) return [];

        var json = await File.ReadAllTextAsync(configPath, cancellationToken);
        var config = JsonSerializer.Deserialize<McpConfigRoot>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (config?.McpServers is null) return [];

        var aggregatedTools = new List<AITool>();

        foreach (var (serverName, entry) in config.McpServers)
        {
            try
            {
                IClientTransport transport = !string.IsNullOrWhiteSpace(entry.Url)
                    ? new SseClientTransport(new SseClientTransportOptions
                    {
                        Name = serverName,
                        Endpoint = new Uri(entry.Url),
                        AdditionalHeaders = entry.Headers
                    })
                    : new StdioClientTransport(new StdioClientTransportOptions
                    {
                        Name = serverName,
                        Command = entry.Command ?? throw new InvalidOperationException($"MCP [{serverName}] 缺少 Command 或 Url"),
                        Arguments = entry.Arguments ?? [],
                        EnvironmentVariables = entry.Env
                    });

                var client = await McpClientFactory.CreateAsync(transport, cancellationToken: cancellationToken);
                _clients.Add(client);

                var tools = await client.ListToolsAsync(cancellationToken: cancellationToken);
                var filtered = entry.AllowedTools is { Length: > 0 }
                    ? tools.Where(t => entry.AllowedTools.Contains(t.Name, StringComparer.OrdinalIgnoreCase))
                    : tools;

                foreach (var tool in filtered)
                {
                    aggregatedTools.Add(tool);
                }

                Console.WriteLine($"[MCP] 已连接 '{serverName}'，加载 {filtered.Count()} 个工具。");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[MCP] 连接 '{serverName}' 失败: {ex.Message}");
                Console.ResetColor();
            }
        }

        return aggregatedTools;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var client in _clients)
        {
            await client.DisposeAsync();
        }
        _clients.Clear();
    }
}
