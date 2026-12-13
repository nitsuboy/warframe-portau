# syntax=docker/dockerfile:1

# Build from the repository root so the GameKit submodule is in the context:
#   docker build -f server/Portau.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore needs both the game and the kit sources; copy those only so a change
# under web/ does not invalidate the restore layer.
COPY server/ server/
COPY gamekit/ gamekit/

RUN dotnet publish server/Portau.Api/Portau.Api.csproj \
    --configuration Release \
    --output /app \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# curl backs the compose healthcheck against /health.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app .

# SQLite lives in /data; the named volume must be writable by the non-root user.
RUN mkdir -p /data && chown app:app /data
USER app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Storage__DataDirectory=/data

EXPOSE 8080

ENTRYPOINT ["dotnet", "Portau.Api.dll"]
