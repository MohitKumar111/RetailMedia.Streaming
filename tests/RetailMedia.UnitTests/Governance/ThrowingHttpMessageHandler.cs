namespace RetailMedia.UnitTests.Governance;

/// <summary>Test double that always throws — simulates a network failure to the FGA service.</summary>
internal sealed class ThrowingHttpMessageHandler : HttpMessageHandler
{
    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        => throw new HttpRequestException("network down");
}
