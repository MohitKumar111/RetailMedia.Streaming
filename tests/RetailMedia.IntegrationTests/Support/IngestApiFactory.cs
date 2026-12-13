using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using RetailMedia.Infrastructure.Governance;
using RetailMedia.Infrastructure.PubSub;
using RetailMedia.Ingest.Api;

namespace RetailMedia.IntegrationTests.Support;

/// <summary>
/// Boots the real <c>RetailMedia.Ingest.Api</c> pipeline in-memory for integration tests.
/// Pub/Sub, Firestore and Auth0 FGA are replaced with NSubstitute doubles; JwtBearer is
/// swapped for a deterministic <see cref="TestAuthHandler"/>.
/// </summary>
public sealed class IngestApiFactory : WebApplicationFactory<IngestApiEntryPoint>
{
    /// <summary>Substitute for the Pub/Sub publisher — set up per test with NSubstitute.</summary>
    public IEventPublisher Publisher { get; } = Substitute.For<IEventPublisher>();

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
            services.RemoveAll<IEventPublisher>().AddSingleton(Publisher);
            services.RemoveAll<IFgaAuthorizer>().AddSingleton(Fga);
            services.RemoveAll<ITenantConfigStore>().AddSingleton(Tenants);

            // Replace every registered authentication scheme with the test scheme.
            services
                .AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }
}
