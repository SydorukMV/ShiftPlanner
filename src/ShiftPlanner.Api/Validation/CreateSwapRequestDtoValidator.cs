using FluentValidation;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Api.Validation;

public sealed class CreateSwapRequestDtoValidator : AbstractValidator<CreateSwapRequestDto>
{
    public CreateSwapRequestDtoValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.ShiftId).GreaterThan(0);
        RuleFor(x => x.ToEmployeeId).GreaterThan(0);
        RuleFor(x => x.CounterShiftId).NotNull().When(x => x.Type == SwapRequestType.Swap).WithMessage("Для обміну потрібно вказати зустрічну зміну.");
        RuleFor(x => x.CounterShiftId).Null().When(x => x.Type == SwapRequestType.Transfer).WithMessage("Для передачі зустрічна зміна не вказується.");
        RuleFor(x => x.Comment).MaximumLength(500);
    }
}
