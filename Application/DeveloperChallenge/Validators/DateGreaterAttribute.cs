using System.ComponentModel.DataAnnotations;

namespace DeveloperChallenge.Validators
{
    public class DateGreaterAttribute : ValidationAttribute
    {
        private readonly string _comparisonProperty;

        // Set the name of the property to compare
        public DateGreaterAttribute(string comparisonProperty)
        {
            _comparisonProperty = comparisonProperty;
        }

        // Validate the date comparison
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is not DateTime currentValue)
                return new ValidationResult("The value must be a DateTime.");

            var comparisonProperty = validationContext.ObjectType.GetProperty(_comparisonProperty);
            if (comparisonProperty is null)
                return new ValidationResult($"The comparison property '{_comparisonProperty}' does not exist.");

            if (comparisonProperty.GetValue(validationContext.ObjectInstance) is not DateTime comparisonValue)
                return new ValidationResult($"The comparison property '{_comparisonProperty}' must be a DateTime.");

            if (currentValue < comparisonValue)
                return new ValidationResult("End date must be later than or equal to start date");

            return ValidationResult.Success;
        }
    }
}
