using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RetailMedia.Infrastructure.Governance;
using RetailMedia.Infrastructure.Options;
using Xunit;

namespace RetailMedia.UnitTests.Governance;

/// <summary>
/// Unit tests for <see cref="Auth0FgaAuthorizer"/>. All outbound HTTP is intercepted by
/// <see cref="StubHttpMessageHandler"/> / <see cref="ThrowingHttpMessageHandler"/> so the tests
/// never touch the real Auth0 FGA service.
/// </summary>
public class Auth0FgaAuthorizerTests
{
    /// <summary>Builds the SUT wired to a canned HTTP response.</summary>
    private static Auth0FgaAuthorizer BuildSut(HttpStatusCode status, object? payload)
    {
        var http = new HttpClient(new StubHttpMessageHandler(status, payload));
        var opts = Options.Create(new Auth0Options
        {
            Domain = "retailmedia.eu.auth0.com",
            Audience = "https://api/insights",
            FgaApiUrl = "https://api.eu1.fga.dev",
            FgaStoreId = "store-1"
        });
        return new Auth0FgaAuthorizer(http, opts, NullLogger<Auth0FgaAuthorizer>.Instance);
    }

    [Fact]
    public async Task CheckAsync_ReturnsTrue_WhenFgaAllows()
    {
        var sut = BuildSut(HttpStatusCode.OK, new { allowed = true });

        var allowed = await sut.CheckAsync("user-42", "viewer", "campaign:camp-1", default);

        allowed.Should().BeTrue();
    }

    [Fact]
    public async Task CheckAsync_ReturnsFalse_WhenFgaDenies()
    {
        var sut = BuildSut(HttpStatusCode.OK, new { allowed = false });

        var allowed = await sut.CheckAsync("user-42", "viewer", "campaign:camp-1", default);

        allowed.Should().BeFalse();
    }

    [Fact]
    public async Task CheckAsync_ReturnsFalse_WhenFgaReturns5xx()
    {
        var sut = BuildSut(HttpStatusCode.InternalServerError, payload: null);

        var allowed = await sut.CheckAsync("user-42", "publisher", "campaign:camp-1", default);

        allowed.Should().BeFalse();
    }

    [Fact]
    public async Task CheckAsync_ReturnsFalse_WhenHttpThrows()
    {
        var http = new HttpClient(new ThrowingHttpMessageHandler());
        var opts = Options.Create(new Auth0Options
        {
            Domain = "d",
            Audience = "a",
            FgaApiUrl = "https://api.eu1.fga.dev",
            FgaStoreId = "s"
        });
        var sut = new Auth0FgaAuthorizer(http, opts, NullLogger<Auth0FgaAuthorizer>.Instance);

        var allowed = await sut.CheckAsync("user-42", "viewer", "campaign:camp-1", default);

        allowed.Should().BeFalse();
    }
}
