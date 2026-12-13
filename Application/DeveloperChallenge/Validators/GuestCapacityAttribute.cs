using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace DeveloperChallenge.Validators
{
    public class GuestCapacityAttribute : ValidationAttribute
    {
        private readonly string _comparisonProperty;

        public GuestCapacityAttribute(string comparisonProperty)
        {
            _comparisonProperty = comparisonProperty;
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is ICollection == false) { return new ValidationResult(ErrorMessage = "Guest required for a room"); }
            var currentValue = ((ICollection)value).Count;

            var comparisonProperty = validationContext.ObjectType.GetProperty(_comparisonProperty);
            if (comparisonProperty is null)
                return new ValidationResult($"The comparison property '{_comparisonProperty}' does not exist.");

            if (comparisonProperty.GetValue(validationContext.ObjectInstance) is not int comparisonValue)
                return new ValidationResult($"The comparison property '{_comparisonProperty}' must be an integer.");

            if (currentValue > comparisonValue)
            {
                return new ValidationResult(ErrorMessage = "Guest number cannot exceed room capacity");
            }

            return ValidationResult.Success;
        }
    }
}
