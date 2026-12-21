using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using CifraId.Services;

namespace CifraId.ModelBinding;

/// <summary>
/// Binds a single action parameter marked with <see cref="CifraId.Attributes.CifraIdAttribute"/>
/// (for example <c>[CifraId] int orderId</c>) by reading the raw value from the value providers
/// (route, query string, etc.) and decoding it. Supports <c>int</c>, <c>long</c>, enums,
/// and nullable versions of these.
/// </summary>
public sealed class CifraIdParameterModelBinder : IModelBinder
{
    /// <inheritdoc />
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var modelType = bindingContext.ModelType;
        var nullableUnderlying = Nullable.GetUnderlyingType(modelType);
        var underlying = nullableUnderlying ?? modelType;
        var isNullable = nullableUnderlying is not null;

        if (underlying != typeof(int) && underlying != typeof(long) && !underlying.IsEnum)
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                $"[CifraId] can only be applied to int, long, enum, or nullable of these types, not '{modelType.Name}'.");
            bindingContext.Result = ModelBindingResult.Failed();
            return Task.CompletedTask;
        }

        var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        var rawValue = valueResult.FirstValue;

        if (string.IsNullOrEmpty(rawValue))
        {
            if (isNullable)
            {
                bindingContext.Result = ModelBindingResult.Success(null);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(
                    bindingContext.ModelName,
                    $"A value for '{bindingContext.ModelName}' is required.");
                bindingContext.Result = ModelBindingResult.Failed();
            }

            return Task.CompletedTask;
        }

        var service = bindingContext.HttpContext.RequestServices
            .GetRequiredService<ICifraIdService>();

        object? decoded;
        if (underlying == typeof(int))
        {
            decoded = service.DecodeId(rawValue);
        }
        else if (underlying == typeof(long))
        {
            decoded = service.DecodeIdLong(rawValue);
        }
        else
        {
            decoded = DecodeEnum(service, underlying, rawValue);
        }

        if (decoded is null)
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                $"Invalid encoded value for '{bindingContext.ModelName}'.");
            bindingContext.Result = ModelBindingResult.Failed();
            return Task.CompletedTask;
        }

        bindingContext.Result = ModelBindingResult.Success(decoded);
        return Task.CompletedTask;
    }

    private static object? DecodeEnum(ICifraIdService service, Type enumType, string rawValue)
    {
        var method = typeof(ICifraIdService)
            .GetMethod(nameof(ICifraIdService.DecodeEnum))!
            .MakeGenericMethod(enumType);
        return method.Invoke(service, [rawValue]);
    }
}
