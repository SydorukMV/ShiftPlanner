using FluentValidation;
using ShiftPlanner.Api.Contracts;

namespace ShiftPlanner.Api.Validation;

public sealed class CreateUnavailabilityDtoValidator : AbstractValidator<CreateUnavailabilityDto>
{
    public CreateUnavailabilityDtoValidator()
    {
        RuleFor(x => x.EndsAt).GreaterThan(x => x.StartsAt).WithMessage("Кінець періоду має бути пізніше за початок.");
        RuleFor(x => x).Must(x => x.EndsAt - x.StartsAt <= TimeSpan.FromDays(31)).WithName("EndsAt").WithMessage("Період недоступності не може перевищувати 31 день.");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Причина є обов'язковою.").MaximumLength(300);
    }
}
