# syntax=docker/dockerfile:1.7

FROM mcr.microsoft.com/dotnet/sdk:11.0-resolute AS source
WORKDIR /workspace

COPY src/Amiasea.NetCore.Host.Worker/ ./src/Amiasea.NetCore.Host.Worker/
COPY Entrypoint.ps1 ./

ENTRYPOINT ["pwsh", "./Entrypoint.ps1"]