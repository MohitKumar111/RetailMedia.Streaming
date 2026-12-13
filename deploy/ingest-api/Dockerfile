# -----------------------------------------------------------------------------
# Ingest API (write plane) — independently buildable container image.
# Build context MUST be the solution root so the shared Contracts + Infrastructure
# projects can be restored:
#   docker build -f deploy/ingest-api/Dockerfile -t ingest-api:local .
# -----------------------------------------------------------------------------
ARG DOTNET_SDK=10.0
ARG DOTNET_RUNTIME=10.0

# --- Restore stage (cache-friendly: csproj only) ---
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_SDK} AS restore
WORKDIR /src
COPY src/RetailMedia.Contracts/RetailMedia.Contracts.csproj              src/RetailMedia.Contracts/
COPY src/RetailMedia.Infrastructure/RetailMedia.Infrastructure.csproj    src/RetailMedia.Infrastructure/
COPY src/RetailMedia.Ingest.Api/RetailMedia.Ingest.Api.csproj            src/RetailMedia.Ingest.Api/
RUN dotnet restore src/RetailMedia.Ingest.Api/RetailMedia.Ingest.Api.csproj

# --- Build + publish ---
FROM restore AS publish
COPY src/RetailMedia.Contracts              src/RetailMedia.Contracts
COPY src/RetailMedia.Infrastructure         src/RetailMedia.Infrastructure
COPY src/RetailMedia.Ingest.Api             src/RetailMedia.Ingest.Api
RUN dotnet publish src/RetailMedia.Ingest.Api/RetailMedia.Ingest.Api.csproj \
      -c Release -o /app/publish \
      /p:UseAppHost=false

# --- Runtime (distroless, non-root) ---
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_RUNTIME} AS runtime
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_gcServer=1
EXPOSE 8080
USER 1000:1000
ENTRYPOINT ["dotnet", "RetailMedia.Ingest.Api.dll"]
