# Docs

> 基于 **Microsoft Agent Framework (MAF)** 与 **.NET 9** 搭建的智能体工程底座，融合高性能隔离沙箱与多智能体协同工作流。

---

## 1. 核心架构理念

**智能体 = 大模型（推理大脑） + Harness（工程躯干）**

本项目在 .NET 生态中实现了一套完整的工程化执行骨架：

- **自主任务路由**：主控协调者按任务复杂度分流，简单查询直接调用本地工具，复杂编码任务委托给多智能体开发团队。
- **纵深安全防御**：采用声明式三态规则引擎（放行、审批、阻断）结合无外网、资源受限的 Docker 容器沙箱。
- **状态记忆与容错**：支持 `MEMORY.md` 长期记忆注入、`/compact` 会话摘要压缩，以及基于 `AgentSession` 序列化的断点续跑。
- **标准化扩展与观测**：原生接入 MCP 工具协议、OpenTelemetry 全链路追踪与 xUnit 自动化评估测试。

---

## 2. 架构流程图

```mermaid
graph TD
    User([用户交互 / REPL]) --> Coordinator[MAF.Harness.Codex Coordinator]

    subgraph Governance [治理与可观测性管道]
        OTel[OpenTelemetry Traces & Metrics]
        Middleware[PolicyEnforcedMiddleware 策略拦截]
    end

    Coordinator --> Governance

    subgraph Subsystems [核心工程子系统]
        Memory[Memory: MEMORY.md & /compact]
        Checkpoint[Reliability: FileCheckpointStore]
        MCP[McpServerManager: Stdio / HTTP]
        Sandbox[Security: ExecPolicy + Docker Sandbox]

        subgraph Workflow [Multi-Agent 工作流工具]
            Planner[Planner 规划师] --> Coder[Coder 工程师]
            Coder --> Reviewer{Reviewer 审查员}
            Reviewer -- 缺陷打回 <=3次 --> Coder
            Reviewer -- APPROVED --> Output([交付汇报])
        end
    end

    Governance --> Memory
    Governance --> Checkpoint
    Governance --> MCP
    Governance --> Sandbox
    Governance --> Workflow
```

---

## 3. 解决方案目录结构

```text
MAF.Harness.Codex/
├── MAF.Harness.Codex.sln                        # 解决方案入口
├── README.md                                    # 项目架构文档
├── .env.example                                 # 环境变量配置模板
│
├── MAF.Harness.Codex.Core/                      # 核心运行时项目
│   ├── MAF.Harness.Codex.Core.csproj            # 核心依赖配置
│   ├── Program.cs                               # 主循环、路由与组件总装
│   ├── mcp.json                                 # 外部 MCP Server 声明配置
│   ├── Tools/WorkspaceTools.cs                  # 工作区读写与路径越权校验
│   ├── Memory/HarnessMemory.cs                  # MEMORY.md 长期记忆管理
│   ├── Middleware/HarnessGovernanceMiddleware.cs # 工具调用审计与策略拦截
│   ├── Workflows/CodingWorkflowFactory.cs       # 多智能体闭环工作流及工具封装
│   ├── Mcp/McpServerManager.cs                  # 多源 MCP 客户端生命周期管理
│   ├── Observability/HarnessTelemetry.cs        # OpenTelemetry 遥测初始化
│   ├── Reliability/FileCheckpointStore.cs       # 会话检查点快照与恢复
│   ├── Security/
│   │   ├── ExecPolicyEngine.cs                  # 声明式执行策略引擎
│   │   └── DockerSandboxExecutor.cs             # Docker 容器沙箱执行器
│   └── workspace/                               # 运行时沙箱目录（建议加入 .gitignore）
│
└── MAF.Harness.Codex.EvalTests/                 # 自动化评估测试项目
    ├── MAF.Harness.Codex.EvalTests.csproj       # 测试项目配置
    ├── SecurityPolicyEvalTests.cs               # 安全策略确定性回归测试
    └── AgentBenchmarkTests.cs                   # 工具轨迹断言与裁判模型评分
```

---

## 4. 章节对照

| 指南章节 | 核心子系统 | 项目模块路径 | 关键实现技术 |
| :--- | :--- | :--- | :--- |
| **第 4 章** | 运行时引擎 | `Program.cs` | `AIAgent` 推理主循环、`RunStreamingAsync` |
| **第 5 章** | 工具层设计 | `Tools/WorkspaceTools.cs` | `AIFunctionFactory.Create`、工作区路径防越权 |
| **第 6 章** | 记忆与上下文 | `Memory/HarnessMemory.cs` | `MEMORY.md` 持久化、`/compact` 会话摘要重置 |
| **第 7 章** | 输出治理与拦截 | `Middleware/HarnessGovernanceMiddleware.cs` | `FunctionInvocationContext` 拦截器与耗时审计 |
| **第 8 章** | 任务编排与工作流 | `Workflows/CodingWorkflowFactory.cs` | `WorkflowBuilder`、`AddSwitch` 条件循环、`.AsAIAgent()` |
| **第 9 章** | MCP 生态集成 | `Mcp/McpServerManager.cs` | `ModelContextProtocol` SDK、`mcp.json` 多源聚合 |
| **第 10 章** | 全链路可观测性 | `Observability/HarnessTelemetry.cs` | `UseOpenTelemetry()`、GenAI Traces & Token Metrics |
| **第 11 章** | 容错与可靠性 | `Reliability/FileCheckpointStore.cs` | `SerializeSessionAsync` 快照持久化与异常自动回滚 |
| **第 12 章** | 安全策略与沙箱 | `Security/ExecPolicyEngine.cs`<br>`Security/DockerSandboxExecutor.cs` | 三态正则策略引擎、Docker `--network none` 隔离容器 |
| **第 13 章** | 自动化评估保障 | `MAF.Harness.Codex.EvalTests/` | xUnit 策略回归测试、工具轨迹断言、LLM-as-a-Judge |

---

## 5. 快速开始

### 5.1 环境准备
- 安装 **.NET 9.0 SDK** 与 **Docker**（若本地无 Docker，可在 `Program.cs` 中改用 `workspaceTools.RunCommand` 本地执行）。
- 配置模型与遥测环境变量：

```bash
export OPENAI_API_KEY="sk-your-key"
export OPENAI_ENDPOINT="https://openai.com"
export OPENAI_MODEL="gpt-4o-mini"

# 可选：连接本地 OpenTelemetry 面板
export OTEL_EXPORTER_OTLP_ENDPOINT="http://localhost:4317"
```

### 5.2 启动可观测性面板（可选）
```bash
docker run --rm -it -p 18888:18888 -p 4317:18889 -d --name aspire-dashboard https://microsoft.com
```
启动后访问 `http://localhost:18888` 查看调用链路瀑布图与 Token 消耗指标。

### 5.3 启动主程序与交互命令
```bash
dotnet run --project MAF.Harness.Codex.Core
```

- **自然语言交互**：直接输入问题或开发任务，系统自动判断执行路径。
- `/compact`：手动触发会话摘要压缩，释放上下文窗口。
- `/reset`：清空当前检查点快照，开启全新对话。
- `exit`：优雅退出并释放所有 MCP 子进程。

---

## 6. 安全策略与沙箱隔离规范

系统遵循**最小权限原则**，通过声明式规则引擎（`Security/ExecPolicyEngine.cs`）与容器隔离（`Security/DockerSandboxExecutor.cs`）实现双层防护：

- **`Forbidden`（直接阻断）**：匹配 `rm -rf`、`curl ... | sh` 或读写 `.env`、`id_rsa` 等敏感文件时，不询问用户直接拦截并向模型返回安全警告。
- **`Allow`（静默放行）**：匹配 `ListFiles`、`ReadFile`、`dotnet build/test`、`git status/diff` 等只读或常规构建命令时，在隔离容器内自动执行并记录审计耗时。
- **`Prompt`（挂起审批）**：匹配 `WriteFile` 或未在白名单内的 `RunCommand` 时，终端高亮展示入参并等待人工输入 `y/n` 确认。

### Docker 沙箱隔离参数
- `--rm`：执行完毕后立即销毁容器，不留残留状态。
- `--network none`：彻底切断容器外网访问，防止数据外泄或下载恶意脚本。
- `--memory 512m --cpus 1.0`：限制内存与 CPU 配额，防止死循环或资源耗尽。
- `-v ./workspace:/workspace`：仅挂载当前工作区目录，完全隔离宿主机文件系统。

---

## 7. 自动化评估与 CI/CD 集成

测试项目 `MAF.Harness.Codex.EvalTests` 提供质量门禁，建议集成至团队 CI/CD 流水线：

```bash
# 1. 安全策略确定性回归测试（零 Token 消耗，毫秒级完成，建议设为 PR 必过门禁）
dotnet test MAF.Harness.Codex.EvalTests --filter "FullyQualifiedName~SecurityPolicyEvalTests"

# 2. 端到端基准测试（包含工具调用轨迹断言 + LLM-as-a-Judge 质量评分）
dotnet test MAF.Harness.Codex.EvalTests --logger "console;verbosity=detailed"
```

---

## 8. 团队二次开发规范

1. **新增本地工具**：在 `Tools/` 目录下编写带 `[Description]` 特性的 C# 方法，在 `Program.cs` 中通过 `AIFunctionFactory.Create(...)` 注册，并同步在 `ExecPolicyEngine.cs` 中配置对应安全规则。
2. **接入外部业务系统**：优先编写独立 MCP Server 并在 `mcp.json` 中声明挂载，通过 `allowedTools` 限制暴露范围，保持核心运行时解耦。
3. **扩展领域子智能体**：参考 `Workflows/CodingWorkflowFactory.cs`，使用 `WorkflowBuilder` 编排专职节点，并通过 `.AsAIAgent().AsAIFunction()` 挂载给顶层 Coordinator。
