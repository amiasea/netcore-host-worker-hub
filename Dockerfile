# syntax=docker/dockerfile:1.7

FROM mcr.microsoft.com/dotnet/sdk:11.0-resolute AS source

COPY NuGet.Config /root/.nuget/NuGet/NuGet.Config
WORKDIR /workspace

# Preinstall vsdbg for VS Code container attach
RUN apt-get update \
    && apt-get install -y --no-install-recommends unzip \
    && curl -sSL https://aka.ms/getvsdbgsh | /bin/sh /dev/stdin -v latest -l /remote_debugger \
    && rm -rf /var/lib/apt/lists/*

COPY src/Amiasea.NetCore.Host.Worker/ ./src/Amiasea.NetCore.Host.Worker/
COPY Entrypoint.ps1 ./

HEALTHCHECK --interval=30s --timeout=10s --start-period=30s --retries=3 \
    CMD curl -fsS --max-time 10 http://localhost:8081/health > /dev/null || exit 1

ENTRYPOINT ["pwsh", "./Entrypoint.ps1"]
