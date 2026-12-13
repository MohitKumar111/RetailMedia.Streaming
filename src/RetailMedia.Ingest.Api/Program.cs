// --------------------------------------------------------------------------------------
// RetailMedia.Ingest.Api  (write plane)
// --------------------------------------------------------------------------------------
// .NET 10 minimal API that captures retail-media engagement events:
//   POST /ad/{campaignId}/impressions
//   POST /ad/{campaignId}/clicks
//   POST /ad/{campaignId}/clickToBasket
//
// Pipeline per request:
//   1. JwtBearer (Auth0 OAuth 2.0 / OIDC) authenticates the caller.
//   2. Auth0 FGA (ReBAC) authorizes the campaign:{id}#publisher relation.
//   3. The validated event is published to a tenant-segregated Pub/Sub topic.
// --------------------------------------------------------------------------------------
#nullable enable

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using RetailMedia.Infrastructure.Governance;
using RetailMedia.Infrastructure.Options;
using RetailMedia.Infrastructure.PubSub;
using RetailMedia.Ingest.Api;

var builder = WebApplication.CreateBuilder(args);

// --- Options bound from appsettings.{Environment}.json ---
builder.Services.Configure<PubSubOptions>(builder.Configuration.GetSection("PubSub"));
builder.Services.Configure<Auth0Options>(builder.Configuration.GetSection("Auth0"));
builder.Services.Configure<FirestoreOptions>(builder.Configuration.GetSection("Firestore"));

// --- Infrastructure services ---
builder.Services.AddSingleton<IEventPublisher, PubSubEventPublisher>();
builder.Services.AddSingleton<ITenantConfigStore, FirestoreTenantConfigStore>();
builder.Services.AddHttpClient<IFgaAuthorizer, Auth0FgaAuthorizer>();

// --- Auth0 OAuth 2.0 / OIDC JWT authentication ---
var auth0 = builder.Configuration.GetSection("Auth0").Get<Auth0Options>()!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opts =>
    {
        opts.Authority = $"https://{auth0.Domain}/";
        opts.Audience = auth0.Audience;
        opts.TokenValidationParameters.NameClaimType = ClaimTypes.NameIdentifier;
    });
builder.Services.AddAuthorization();

// --- OpenTelemetry (traces + Prometheus metrics) ---
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("retailmedia-ingest-api"))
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

// Write-plane POST /ad/{campaignId}/* routes live in AdEventsController.
app.MapControllers();

app.Run();
