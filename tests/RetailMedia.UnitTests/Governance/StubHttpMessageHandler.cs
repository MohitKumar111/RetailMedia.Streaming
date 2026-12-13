using System.Net;
using System.Text;
using System.Text.Json;

namespace RetailMedia.UnitTests.Governance;

/// <summary>Test double that always returns a canned HTTP response.</summary>
internal sealed class StubHttpMessageHandler(HttpStatusCode status, object? payload) : HttpMessageHandler
{
    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = payload is null ? "" : JsonSerializer.Serialize(payload);
        var response = new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        return Task.FromResult(response);
    }
}
