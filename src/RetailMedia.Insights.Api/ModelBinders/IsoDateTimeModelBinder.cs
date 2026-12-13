// --------------------------------------------------------------------------------------
// IsoDateTimeModelBinder
// --------------------------------------------------------------------------------------
// Custom MVC model binder for DateTime(?) query/route parameters that tolerates the
// "+" → space corruption that ASP.NET Core's query collection applies. Without this,
// a client calling e.g. ?from=2026-12-13T00:00:00+00:00 sees the "+" decoded to a
// space, and the default DateTime binder then rejects the value with a 400.
//
// The binder:
//   1. Reads the raw string for the parameter.
//   2. Re-inserts the "+" if the string contains an embedded space (common for ISO
//      offsets like "+00:00" / "+05:30").
//   3. Parses with InvariantCulture, AssumeUniversal + AdjustToUniversal so every
//      downstream consumer gets a UTC DateTime regardless of the offset supplied.
// --------------------------------------------------------------------------------------
#nullable enable

using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace RetailMedia.Insights.Api.ModelBinders;

internal sealed class IsoDateTimeModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var result = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (result == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, result);
        var raw = result.FirstValue;

        // Empty query value → null for nullable types; default(DateTime) for non-nullable.
        if (string.IsNullOrWhiteSpace(raw))
        {
            bindingContext.Result = ModelBindingResult.Success(null);
            return Task.CompletedTask;
        }

        // Restore "+" that was decoded to a space in the query string.
        var normalized = raw.Contains(' ') ? raw.Replace(' ', '+') : raw;

        if (DateTime.TryParse(normalized, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            bindingContext.Result = ModelBindingResult.Success(parsed);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName, $"The value '{raw}' is not a valid ISO-8601 date-time.");
        }

        return Task.CompletedTask;
    }
}
