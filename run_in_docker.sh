#!/bin/bash

mkdir -p workspace/packages

docker run --rm -it \
-v ${PWD}:/workspace \
-v ${PWD}/workspace/packages:/root/.nuget/packages \
-w /workspace \
--platform linux/amd64 \
--network host \
--dns 223.5.5.5 \
--dns 8.8.8.8 \
mcr.microsoft.com/dotnet/sdk:9.0 bash