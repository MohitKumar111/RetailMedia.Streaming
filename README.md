# RetailMedia.Streaming (.NET 10)

Real-Time Retail Media Streaming Platform — reference implementation of the solution
described in `Retail_Media_Streaming_Architecture_Brief.pdf` and the accompanying
draw.io architecture diagram.

## Solution layout

```
src/
  RetailMedia.Contracts/        Shared DTOs: inbound events + outbound insights
  RetailMedia.Infrastructure/   Pub/Sub publisher, ClickHouse reader, Auth0 FGA + Firestore clients
  RetailMedia.Ingest.Api/       .NET 10 POST APIs (MVC controllers)  -> GKE "ingest" node pool
  RetailMedia.Insights.Api/     .NET 10 GET  APIs (MVC controllers)  -> GKE "insights" node pool
deploy/
  ingest-api/                   Independent microservice: Dockerfile + k8s/ + cloudbuild.yaml
  insights-api/                 Independent microservice: Dockerfile + k8s/ + cloudbuild.yaml
  clickhouse/                   ClickHouse Cloud (europe-west2) schema + materialized views
```

## Independent microservice deployment

Each API ships as its own container with its own namespace, ServiceAccount, ConfigMap,
Secret, Deployment, Service, HPA, PDB, NetworkPolicy, Kustomization and Cloud Build
pipeline. The two can be built, versioned and rolled out independently.

Build locally (context must be the solution root — the shared libs live there):

```bash
docker build -f deploy/ingest-api/Dockerfile   -t retailmedia-ingest-api:local   .
docker build -f deploy/insights-api/Dockerfile -t retailmedia-insights-api:local .
```

Deploy with `kubectl` + Kustomize — each bundle is self-contained:

```bash
kubectl apply -k deploy/ingest-api/k8s      # namespace retailmedia-ingest
kubectl apply -k deploy/insights-api/k8s    # namespace retailmedia-insights
```

CI/CD (Cloud Build) is also split — each pipeline is wired to its own path trigger so
changes to one service never rebuild the other:

```
deploy/ingest-api/cloudbuild.yaml      # trigger: src/RetailMedia.Ingest.Api/** | Contracts | Infrastructure | deploy/ingest-api/**
deploy/insights-api/cloudbuild.yaml    # trigger: src/RetailMedia.Insights.Api/** | Contracts | Infrastructure | deploy/insights-api/**
```

## Request surface

Both APIs expose their routes through MVC controllers — discoverable in Swagger via
`AddControllers()` / `MapControllers()`.

### Ingest (POST, write plane) — [AdEventsController](src/RetailMedia.Ingest.Api/Controllers/AdEventsController.cs)
```
POST /ad/{campaignId}/clicks
POST /ad/{campaignId}/impressions
POST /ad/{campaignId}/clickToBasket
```

### Insights (GET, read plane) — [CampaignMetricsController](src/RetailMedia.Insights.Api/Controllers/CampaignMetricsController.cs)
```
GET  /ad/{campaignId}/clicks           ?from={iso8601}&to={iso8601}
GET  /ad/{campaignId}/impressions      ?from={iso8601}&to={iso8601}
GET  /ad/{campaignId}/clickToBasket    ?from={iso8601}&to={iso8601}
```

`from` and `to` are bound as `DateTime` via a custom
[IsoDateTimeModelBinder](src/RetailMedia.Insights.Api/ModelBinders/IsoDateTimeModelBinder.cs)
that tolerates the `+00:00` → space corruption the query string applies to ISO-8601
offsets. Both default to the last 24 hours when omitted. Callers must send an
`X-Tenant-Id` header.

Both APIs sit behind Apigee, authenticate via Auth0 (OAuth 2.0 / OIDC JWT) and are
authorized per-campaign via Auth0 FGA ReBAC (`campaign:{id}#viewer`, `retailer:{id}#admin`).

## Data flow (summary)

1. Apigee -> Ingest API publishes a validated event to Pub/Sub (tenant-segregated topic).
2. Malformed events are routed to a Pub/Sub Dead-Letter Topic.
3. Cloud Dataflow (orchestrated by Cloud Composer/Airflow) attributes clicks to
   add-to-cart actions and writes to ClickHouse Cloud (real-time) and BigQuery (history).
4. Insights API reads sub-second aggregates from ClickHouse Cloud in europe-west2.
5. OpenTelemetry -> Prometheus -> Grafana + GCP Cloud Ops observe the whole stack.

## Tests

```
tests/
  RetailMedia.UnitTests/          xUnit + NSubstitute — contracts, Auth0 FGA, insight DTOs
  RetailMedia.IntegrationTests/   WebApplicationFactory — both APIs, test auth + fakes
```

```bash
dotnet test tests/RetailMedia.UnitTests
dotnet test tests/RetailMedia.IntegrationTests
dotnet test              # run the whole suite
```

Integration tests spin up each API in-memory, replacing JwtBearer with a `TestAuthHandler`
that always issues `sub = user-test`, and swap Pub/Sub, ClickHouse, Firestore and Auth0 FGA
with NSubstitute doubles.

## Health endpoints

Both APIs expose anonymous health probes consumed by the Kubernetes probes in
`deploy/*/k8s/deployment.yaml`:

```
GET /health         # aggregate (liveness + readiness checks)
GET /health/live    # liveness only  (tag: live)
GET /health/ready   # readiness only (tag: ready)
```

Each response is JSON with per-check status, duration and any error message, so
operators can distinguish "process alive" from "all dependencies reachable".

## Prerequisites (local development)

| Requirement | Version | Notes |
|-------------|---------|-------|
| **.NET SDK** | **10.0** | `net10.0` is the target framework for every project. Download: <https://dotnet.microsoft.com/download/dotnet/10.0> |
| **IDE** | Visual Studio 2022 17.11+ *or* Visual Studio 2025 *or* VS Code 1.90+ | VS 2022 17.11+ ships the .NET 10 workload; VS 2025 includes it out of the box. |
| **VS Code extensions** | C# Dev Kit (`ms-dotnettools.csdevkit`), C# (`ms-dotnettools.csharp`) | Install from the Marketplace or run `code --install-extension ms-dotnettools.csdevkit`. |
| **Git** | any recent version | For cloning the repo. |
| **PowerShell / Bash** | shell of choice | All commands below work in both. |
| **Docker Desktop** | *optional* | Only required if you want to build the container images (`docker build -f deploy/ingest-api/Dockerfile .`). Not needed for `dotnet run`. |
| **GCP / Auth0 / ClickHouse Cloud** | *not required locally* | The Insights API ships dev stubs (see below) that let you exercise every endpoint without any external services. |

Verify the toolchain:

```bash
dotnet --list-sdks          # expect a 10.x entry
dotnet --list-runtimes      # expect Microsoft.AspNetCore.App 10.x
```

### One-time: restore NuGet packages

Package references now include `Microsoft.AspNetCore.Authentication.JwtBearer 10.0.0`
and the OpenTelemetry 1.21.x stack (both cleared known CVEs). Restore once after
cloning:

```bash
dotnet restore RetailMedia.Streaming.sln
```

## Build

```bash
dotnet build RetailMedia.Streaming.sln
```

The clean build should finish with `0 Warning(s), 0 Error(s)`.

### Build from Visual Studio 2022 / 2025

1. `File → Open → Project/Solution…` and pick `RetailMedia.Streaming.sln`.
2. Set **Solution Configuration** to `Debug`.
3. `Build → Build Solution` (**Ctrl+Shift+B**).

### Build from VS Code

1. `File → Open Folder…` and pick the repository root.
2. Accept the C# Dev Kit prompt that offers to load the solution.
3. Run **"Tasks: Run Build Task"** (**Ctrl+Shift+B**) or in a terminal: `dotnet build`.

## Run locally

Each API ships a [launchSettings.json](src/RetailMedia.Insights.Api/Properties/launchSettings.json)
that pins the port and sets `ASPNETCORE_ENVIRONMENT=Development`, so no env vars need
to be exported on the CLI:

| API                        | URL                      | Environment  |
|----------------------------|--------------------------|--------------|
| `RetailMedia.Ingest.Api`   | `http://localhost:5000`  | Development  |
| `RetailMedia.Insights.Api` | `http://localhost:5100`  | Development  |

### Insights API (GET / read plane) — dummy data mode

When `ASPNETCORE_ENVIRONMENT=Development`, the Insights API swaps three external
dependencies for in-process helpers under
[src/RetailMedia.Insights.Api/Helpers/](src/RetailMedia.Insights.Api/Helpers/):

- [`InMemoryInsightsRepository`](src/RetailMedia.Insights.Api/Helpers/InMemoryInsightsRepository.cs) — deterministic hourly series per (campaign, bucket); no ClickHouse required.
- [`AllowAllFgaAuthorizer`](src/RetailMedia.Insights.Api/Helpers/AllowAllFgaAuthorizer.cs) — grants every FGA relation check; no Auth0 FGA store required.
- [`DevAuthHandler`](src/RetailMedia.Insights.Api/Helpers/DevAuthHandler.cs) — signs every request in as `dev-user`; no Auth0 JWT required.

```bash
dotnet run --project src/RetailMedia.Insights.Api
```

Then exercise the endpoints (pass the `X-Tenant-Id` header; `from`/`to` default to the
last 24 hours when omitted):

```bash
curl -H "X-Tenant-Id: acme" \
  "http://localhost:5100/ad/camp-42/clicks?from=2026-12-13T00:00:00Z&to=2026-12-13T06:00:00Z"
curl -H "X-Tenant-Id: acme" "http://localhost:5100/ad/camp-42/impressions"
curl -H "X-Tenant-Id: acme" "http://localhost:5100/ad/camp-42/clickToBasket"
curl                           http://localhost:5100/health
```

In any other environment the real `ClickHouseInsightsRepository`, `Auth0FgaAuthorizer`
and `AddJwtBearer` are wired instead — no dev code is on the production path.

### Ingest API (POST / write plane)

```bash
dotnet run --project src/RetailMedia.Ingest.Api
```

The Ingest API does **not** ship dev stubs. POSTs require a real Auth0 JWT and a
reachable Pub/Sub topic; use the integration tests
(`tests/RetailMedia.IntegrationTests`) if you only need to exercise the write path.

### Running from Visual Studio

Right-click **RetailMedia.Insights.Api** → **Set as Startup Project** → **F5**. The
`launchSettings.json` profile already sets `ASPNETCORE_ENVIRONMENT=Development` and the
port, so no manual configuration is needed. To run both APIs together, enable
**Multiple startup projects** under the solution properties.

### Running from VS Code

A workspace launch config is checked in at [.vscode/launch.json](.vscode/launch.json)
with three debug targets:

- **Ingest API (Development)** — attaches to `RetailMedia.Ingest.Api` on port 5000.
- **Insights API (Development)** — attaches to `RetailMedia.Insights.Api` on port 5100.
- **Both APIs (Development)** — compound that launches both in one keypress.

With the C# Dev Kit installed, pick a target from the **Run and Debug** dropdown
(`Ctrl+Shift+D`) and press **F5**. A `preLaunchTask` runs `dotnet build` first via
[.vscode/tasks.json](.vscode/tasks.json). Alternatively, run the `dotnet run` commands
above in the integrated terminal.

> **Windows port-squat gotcha**: stopping the VS Code debugger with the red square
> doesn't always reap the `*.exe` child, so a subsequent F5 can fail with
> `Failed to bind to address … address already in use`. If that happens, free the port
> with:
> ```powershell
> Get-NetTCPConnection -LocalPort 5000,5100 -ErrorAction SilentlyContinue |
>   Select-Object -ExpandProperty OwningProcess -Unique |
>   ForEach-Object { Stop-Process -Id $_ -Force }
> ```
