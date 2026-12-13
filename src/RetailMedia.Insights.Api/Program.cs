// --------------------------------------------------------------------------------------
// RetailMedia.Insights.Api  (read plane)
// --------------------------------------------------------------------------------------
// .NET 10 minimal API that serves sub-second campaign metrics to dashboards:
//   GET /ad/{campaignId}/impressions
//   GET /ad/{campaignId}/clicks
//   GET /ad/{campaignId}/clickToBasket
//
// Pipeline per request:
//   1. JwtBearer (Auth0 OAuth 2.0 / OIDC) authenticates the caller.
//   2. Auth0 FGA (ReBAC) authorizes the campaign:{id}#viewer relation.
//   3. A 5-second in-memory cache absorbs repeated dashboard refreshes.
//   4. On cache miss the repository reads a pre-aggregated rollup from ClickHouse Cloud.
// --------------------------------------------------------------------------------------
#nullable enable

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using RetailMedia.Infrastructure.ClickHouse;
using RetailMedia.Infrastructure.Governance;
using RetailMedia.Infrastructure.Options;
using RetailMedia.Insights.Api;
using RetailMedia.Insights.Api.Helpers;

var builder = WebApplication.CreateBuilder(args);

// --- Options bound from appsettings.{Environment}.json ---
builder.Services.Configure<ClickHouseOptions>(builder.Configuration.GetSection("ClickHouse"));
builder.Services.Configure<Auth0Options>(builder.Configuration.GetSection("Auth0"));
builder.Services.Configure<FirestoreOptions>(builder.Configuration.GetSection("Firestore"));

// --- Infrastructure services ---
// In Development we swap every external dependency for an in-process stub so the
// GET endpoints return deterministic sample data without ClickHouse, Auth0 or FGA.
// Any other environment (Staging, Production) wires the real clients.
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IInsightsRepository, InMemoryInsightsRepository>();
    builder.Services.AddSingleton<IFgaAuthorizer, AllowAllFgaAuthorizer>();
}
else
{
    builder.Services.AddSingleton<IInsightsRepository, ClickHouseInsightsRepository>();
    builder.Services.AddHttpClient<IFgaAuthorizer, Auth0FgaAuthorizer>();
}
builder.Services.AddSingleton<ITenantConfigStore, FirestoreTenantConfigStore>();
builder.Services.AddMemoryCache();

// --- Authentication ---
// Development: a tiny AuthenticationHandler that signs every request in as "dev-user"
//              so EnsureViewerAsync finds a sub claim without a real JWT.
// Other environments: standard Auth0 OAuth 2.0 / OIDC JWT bearer validation.
if (builder.Environment.IsDevelopment())
{
    builder.Services
        .AddAuthentication(DevAuthHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, DevAuthHandler>(DevAuthHandler.SchemeName, _ => { });
}
else
{
    var auth0 = builder.Configuration.GetSection("Auth0").Get<Auth0Options>()!;
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(opts =>
        {
            opts.Authority = $"https://{auth0.Domain}/";
            opts.Audience = auth0.Audience;
            opts.TokenValidationParameters.NameClaimType = ClaimTypes.NameIdentifier;
        });
}
builder.Services.AddAuthorization();

// --- OpenTelemetry (traces + Prometheus metrics) ---
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("retailmedia-insights-api"))
    .WithTracing(t => t.AddAspNetCoreInstrumentation()
                       .AddHttpClientInstrumentation()
                       .AddOtlpExporter())
    .WithMetrics(m => m.AddAspNetCoreInstrumentation()
                       .AddHttpClientInstrumentation()
                       .AddRuntimeInstrumentation()
                       .AddPrometheusExporter());

builder.Services.AddApiHealthChecks();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapPrometheusScrapingEndpoint();
app.MapSwagger();
app.UseSwaggerUI();

app.MapApiHealthChecks();

// Read-plane GET /ad/{campaignId}/* routes live in CampaignMetricsController.
app.MapControllers();

app.Run();
