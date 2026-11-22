using FluentValidation;
using ShiftPlanner.Api.Contracts;

namespace ShiftPlanner.Api.Validation;

public sealed class UpdateShiftDtoValidator : AbstractValidator<UpdateShiftDto>
{
    public UpdateShiftDtoValidator()
    {
        RuleFor(x => x.WorkZoneId).GreaterThan(0).WithMessage("Робоча зона є обов'язковою.");
        RuleFor(x => x.ShiftTypeId).GreaterThan(0).WithMessage("Тип зміни є обов'язковим.");
        RuleFor(x => x.RequiredEmployees).InclusiveBetween(1, 20).WithMessage("Потрібна кількість працівників має бути від 1 до 20.");
        RuleFor(x => x.StartsAt).Must(d => d.Minute == 0 && d.Second == 0).WithMessage("Зміна має починатися на початку години.");
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Version).NotEmpty().WithMessage("Потрібна версія запису (Version).")
            .Must(BeBase64).WithMessage("Version має бути рядком Base64.");
    }

    private static bool BeBase64(string value) => Convert.TryFromBase64String(value, new byte[value.Length], out _);
}
