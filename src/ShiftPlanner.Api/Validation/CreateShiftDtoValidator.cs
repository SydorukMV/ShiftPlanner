using FluentValidation;
using ShiftPlanner.Api.Contracts;

namespace ShiftPlanner.Api.Validation;

public sealed class CreateShiftDtoValidator : AbstractValidator<CreateShiftDto>
{
    public CreateShiftDtoValidator()
    {
        RuleFor(x => x.WorkZoneId).GreaterThan(0).WithMessage("Робоча зона є обов'язковою.");
        RuleFor(x => x.ShiftTypeId).GreaterThan(0).WithMessage("Тип зміни є обов'язковим.");
        RuleFor(x => x.RequiredEmployees).InclusiveBetween(1, 20).WithMessage("Потрібна кількість працівників має бути від 1 до 20.");
        RuleFor(x => x.StartsAt).Must(d => d.Minute == 0 && d.Second == 0).WithMessage("Зміна має починатися на початку години.");
        RuleFor(x => x.Status).IsInEnum();
    }
}
