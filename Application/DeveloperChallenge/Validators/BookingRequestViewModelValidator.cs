using DeveloperChallenge.ViewModels;
using FluentValidation;

namespace DeveloperChallenge.Validators
{
    public class BookingRequestViewModelValidator : AbstractValidator<BookingRequestViewModel>
    {
        public BookingRequestViewModelValidator()
        {
            RuleFor(x => x.Customer)
                .NotNull()
                .WithMessage("Customer must be specified.")
                .SetValidator(new CustomerViewModelValidator());
            RuleFor(x => x.Hotel).NotNull().NotEmpty().WithMessage("Hotel must be specified.");
            RuleFor(x => x.Rooms).NotNull().NotEmpty().WithMessage("Rooms must be specified.");
            RuleFor(x => x.StartDate).NotNull().NotEmpty().WithMessage("StartDate must be specified.").LessThanOrEqualTo(x => x.EndDate).WithMessage("StartDate must be less than EndDate.").Must(NotPreviousDate).WithMessage("StartDate must be a future date.");
            RuleFor(x => x.EndDate).NotNull().NotEmpty().WithMessage("EndDate must be specified.").GreaterThanOrEqualTo(x => x.StartDate).WithMessage("EndDate must be greater than StartDate.");            
        }

        private bool NotPreviousDate(DateTime dateTime)
        {
            DateOnly date = DateOnly.FromDateTime(dateTime);
            return !(date < DateOnly.FromDateTime(DateTime.Now));
        }

    }
}
