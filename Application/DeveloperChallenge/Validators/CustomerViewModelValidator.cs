using DeveloperChallenge.ViewModels;
using FluentValidation;

namespace DeveloperChallenge.Validators
{
    public class CustomerViewModelValidator : AbstractValidator<CustomerViewModel>
    {
        public CustomerViewModelValidator()
        {
            RuleFor(x => x.Email)
                .EmailAddress()
                .WithMessage("Customer email must be a valid email address.");
            RuleFor(x => x.Phone)
                .NotEmpty()
                .WithMessage("Customer phone number must be specified.")
                .Matches(@"^\+?[0-9\s\-\(\)]{7,}$")
                .WithMessage("Customer phone number must be a valid phone number.");
        }
    }
}
