#!/bin/bash

# 1. 创建解决方案
dotnet new sln -n MAF.Harness.Codex

# 2. 创建核心运行时项目与分层目录
dotnet new console -n MAF.Harness.Codex.Core -f net9.0
mkdir -p MAF.Harness.Codex.Core/{Tools,Memory,Middleware,Workflows,Mcp,Observability,Reliability,Security,workspace}

# 3. 创建自动化评估测试项目并建立引用
dotnet new xunit -n MAF.Harness.Codex.EvalTests -f net9.0
dotnet add MAF.Harness.Codex.EvalTests reference MAF.Harness.Codex.Core

# 4. 将项目加入解决方案
dotnet sln add MAF.Harness.Codex.Core/MAF.Harness.Codex.Core.csproj
dotnet sln add MAF.Harness.Codex.EvalTests/MAF.Harness.Codex.EvalTests.csproj
