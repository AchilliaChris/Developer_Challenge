using DeveloperChallenge.ViewModels;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace DeveloperChallenge.Validators
{
    public class BookingRequestViewModelValidator : AbstractValidator<BookingRequestViewModel>
    {
        public BookingRequestViewModelValidator()
        {
            RuleFor(x => x.Customer).NotNull().WithMessage("Customer must be specified.");
            RuleFor(x => x.Customer.Email).EmailAddress().WithMessage("Customer email must be a valid email address.")
                .EmailAddress().WithMessage("A valid email address is required.");
            RuleFor(x => x.Customer.Phone).NotEmpty().WithMessage("Customer phone number must be specified.")
                .Matches(@"^\+?[0-9\s\-\(\)]{7,}$").WithMessage("Customer phone number must be a valid phone number.");
            RuleFor(x => x.Hotel).NotNull().WithMessage("Hotel must be specified.");
            RuleFor(x => x.Rooms).NotNull().WithMessage("Rooms must be specified.");
            RuleFor(x => x.StartDate).LessThan(x => x.EndDate).WithMessage("StartDate must be less than EndDate.").Must(NotPreviousDate).WithMessage("StartDate must be less than EndDate.");
            RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate).WithMessage("EndDate must be greater than StartDate.");            
        }

        private bool NotPreviousDate(DateTime dateTime)
        {
            DateOnly date = DateOnly.FromDateTime(dateTime);
            return !(date < DateOnly.FromDateTime(DateTime.Now));
        }

    }
}
