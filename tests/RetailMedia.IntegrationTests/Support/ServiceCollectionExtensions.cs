using Microsoft.Extensions.DependencyInjection;

namespace RetailMedia.IntegrationTests.Support;

/// <summary>Small helpers used by the integration-test <see cref="Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory{T}"/> factories.</summary>
internal static class ServiceCollectionExtensions
{
    /// <summary>Removes every registration of <typeparamref name="T"/> from the service collection.</summary>
    public static IServiceCollection RemoveAll<T>(this IServiceCollection services)
    {
        var doomed = services.Where(d => d.ServiceType == typeof(T)).ToList();
        foreach (var descriptor in doomed)
            services.Remove(descriptor);
        return services;
    }
}
