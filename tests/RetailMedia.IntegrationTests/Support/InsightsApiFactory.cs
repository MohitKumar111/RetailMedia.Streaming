using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using RetailMedia.Infrastructure.ClickHouse;
using RetailMedia.Infrastructure.Governance;
using RetailMedia.Insights.Api;

namespace RetailMedia.IntegrationTests.Support;

/// <summary>
/// Boots the real <c>RetailMedia.Insights.Api</c> pipeline in-memory for integration tests.
/// ClickHouse, Firestore and Auth0 FGA are replaced with NSubstitute doubles; JwtBearer is
/// swapped for a deterministic <see cref="TestAuthHandler"/>.
/// </summary>
public sealed class InsightsApiFactory : WebApplicationFactory<InsightsApiEntryPoint>
{
    /// <summary>Substitute for the ClickHouse insights repository.</summary>
    public IInsightsRepository Repository { get; } = Substitute.For<IInsightsRepository>();

    /// <summary>Substitute for the Auth0 FGA authorizer.</summary>
    public IFgaAuthorizer Fga { get; } = Substitute.For<IFgaAuthorizer>();

    /// <summary>Substitute for the Firestore tenant-config store.</summary>
    public ITenantConfigStore Tenants { get; } = Substitute.For<ITenantConfigStore>();

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IInsightsRepository>().AddSingleton(Repository);
            services.RemoveAll<IFgaAuthorizer>().AddSingleton(Fga);
            services.RemoveAll<ITenantConfigStore>().AddSingleton(Tenants);

            services
                .AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }
}
