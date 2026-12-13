using System.ComponentModel.DataAnnotations;

namespace DeveloperChallenge.Validators
{
    public class FutureDateAttribute : ValidationAttribute
    {
        public FutureDateAttribute()
        {
            
        }

        // Validate the date comparison
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is not DateTime currentValue)
                return new ValidationResult("The value must be a DateTime.");

            var comparisonValue = DateTime.Now;

            if (currentValue < comparisonValue)
            {
                return new ValidationResult(ErrorMessage = "Start date must be in the future");
            }

            return ValidationResult.Success;
        }
    }
}
