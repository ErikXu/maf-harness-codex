# maf-harness-codex

## 说明

使用 microsoft agent-framework 实现《智能体 Harness 工程》，对标 codex 模式

- microsoft agent-framework

<https://github.com/microsoft/agent-framework>

- 智能体 Harness 工程指南

<https://yeasy.gitbook.io/harness_engineering_guide>

## 项目目录树

``` bash
maf-harness-codex/
├── MAF.Harness.Codex.sln                        # 解决方案文件
├── README.md                                    # 架构说明与启动指南
├── .env.example                                 # 环境变量配置模板
│
├── MAF.Harness.Codex.Core/                      # 【主项目】Harness 核心运行时与子系统
│   ├── MAF.Harness.Codex.Core.csproj            # 主项目 NuGet 依赖配置
│   ├── Program.cs                               # 运行时主循环、REPL 交互与全组件装配 (第 4、10、11 章)
│   ├── mcp.json                                 # 外部 MCP Server 生态声明式配置文件 (第 9 章)
│   │
│   ├── Tools/                                   # 【第 5 章】工具层设计
│   │   └── WorkspaceTools.cs                    # 本地文件读写、目录列举与安全路径解析
│   │
│   ├── Memory/                                  # 【第 6 章】记忆与上下文子系统
│   │   └── HarnessMemory.cs                     # 基于 MEMORY.md 的长期记忆持久化与注入
│   │
│   ├── Middleware/                              # 【第 7 章】输出治理与调用拦截
│   │   └── HarnessGovernanceMiddleware.cs       # 工具调用审计、耗时统计与策略中间件管线
│   │
│   ├── Workflows/                               # 【第 8 章】任务编排与多智能体工作流
│   │   └── CodingWorkflowFactory.cs             # Planner -> Coder -> Reviewer 闭环工作流及 .AsAIAgent() 工具封装
│   │
│   ├── Mcp/                                     # 【第 9 章】MCP 生态集成
│   │   └── McpServerManager.cs                  # 多源 Stdio / HTTP MCP 客户端生命周期与白名单管理
│   │
│   ├── Observability/                           # 【第 10 章】生产级可观测性
│   │   └── HarnessTelemetry.cs                  # OpenTelemetry GenAI Traces 与 Metrics 初始化
│   │
│   ├── Reliability/                             # 【第 11 章】容错与可靠性工程
│   │   └── FileCheckpointStore.cs               # 基于 AgentSession 序列化的快照保存与崩溃恢复
│   │
│   ├── Security/                                # 【第 12 章】安全体系与沙箱隔离 (Codex 核心特色)
│   │   ├── ExecPolicyEngine.cs                  # 声明式执行策略引擎（Allow / Prompt / Forbidden）
│   │   └── DockerSandboxExecutor.cs             # 无外网、资源受限的 Docker 容器沙箱执行器
│   │
│   └── workspace/                               # 【运行时沙箱目录】（建议加入 .gitignore）
│       ├── MEMORY.md                            # 动态生成的项目长期记忆文件
│       └── .checkpoints/                        # 会话断点快照目录（latest.json）
│
└── MAF.Harness.Codex.EvalTests/                 # 【第 13 章】自动化评估与基准测试套件
    ├── MAF.Harness.Codex.EvalTests.csproj       # 测试项目配置
    ├── SecurityPolicyEvalTests.cs               # 安全策略规则 100% 准确率确定性回归测试
    └── AgentBenchmarkTests.cs                   # 工具轨迹断言 + LLM-as-a-Judge 端到端评估
```

## MAC colima 设置

``` bash
colima stop
colima start --cpu 4 --memory 8 --vm-type=vz --vz-rosetta
```