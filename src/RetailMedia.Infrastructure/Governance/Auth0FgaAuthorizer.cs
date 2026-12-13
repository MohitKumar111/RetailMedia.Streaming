using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RetailMedia.Infrastructure.Options;

namespace RetailMedia.Infrastructure.Governance;

/// <summary>
/// Calls the Auth0 FGA <c>/check</c> endpoint. Network or HTTP errors are logged and treated
/// as a denial — fail-closed is the correct default for any authorization decision.
/// </summary>
public sealed class Auth0FgaAuthorizer(
    HttpClient http,
    IOptions<Auth0Options> options,
    ILogger<Auth0FgaAuthorizer> logger) : IFgaAuthorizer
{
    private readonly Auth0Options _opts = options.Value;

    /// <inheritdoc />
    public async Task<bool> CheckAsync(string userSub, string relation, string objectRef, CancellationToken ct)
    {
        var url = $"{_opts.FgaApiUrl.TrimEnd('/')}/stores/{_opts.FgaStoreId}/check";
        var body = new
        {
            tuple_key = new { user = $"user:{userSub}", relation, @object = objectRef }
        };

        try
        {
            using var response = await http.PostAsJsonAsync(url, body, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("FGA check failed {Status} for {User} {Relation} {Object}",
                    response.StatusCode, userSub, relation, objectRef);
                return false;
            }

            var payload = await response.Content.ReadFromJsonAsync<FgaCheckResponse>(cancellationToken: ct);
            return payload?.Allowed ?? false;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "FGA check error for {User} {Relation} {Object}", userSub, relation, objectRef);
            return false;
        }
    }
}
