using FluentValidation;
using InventoryHold.Contracts.Requests;

namespace InventoryHold.WebApi.Validators;

public sealed class CreateHoldRequestValidator : AbstractValidator<CreateHoldRequest>
{
    public CreateHoldRequestValidator()
    {
        RuleFor(x => x.Items)
            .NotNull().WithMessage("Items are required.")
            .Must(items => items != null && items.Count > 0)
                .WithMessage("At least one item is required.")
            .Must(items => items == null || items.Count <= 50)
                .WithMessage("A single hold cannot contain more than 50 items.")
            .Must(items => items == null ||
                items.Select(i => i.Sku?.Trim().ToLowerInvariant()).Distinct().Count() == items.Count)
                .WithMessage("Duplicate SKUs in the request are not allowed.");

        RuleForEach(x => x.Items).SetValidator(new HoldItemDtoValidator());

        RuleFor(x => x.TtlMinutes)
            .InclusiveBetween(1, 60)
            .When(x => x.TtlMinutes.HasValue)
            .WithMessage("TtlMinutes must be between 1 and 60.");
    }
}

public sealed class HoldItemDtoValidator : AbstractValidator<HoldItemDto>
{
    public HoldItemDtoValidator()
    {
        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage("Sku is required.")
            .MaximumLength(64);

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than 0.")
            .LessThanOrEqualTo(1000).WithMessage("Quantity cannot exceed 1000.");
    }
}
