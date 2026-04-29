using FluentValidation;

namespace InventoryHold.WebApi.Filters;

public static class ValidationEndpointFilterExtensions
{
    public static async ValueTask<object?> ValidateAsync<T>(IValidator<T>? validator, T value)
    {
        if (validator is null) return null;
        var result = await validator.ValidateAsync(value);
        if (!result.IsValid) throw new ValidationException(result.Errors);
        return null;
    }
}
