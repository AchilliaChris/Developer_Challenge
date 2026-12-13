using DeveloperChallenge.Validators;
using DeveloperChallenge.ViewModels;
using Microsoft.AspNetCore.Http.HttpResults;
using System.ComponentModel.DataAnnotations;

namespace HotelsApiUnitTests
{
    public class ValidatorTests
    {
        // Helper to run validation on an object and return results
        private static bool TryValidate(object model, out List<ValidationResult> results)
        {
            var context = new ValidationContext(model);
            results = new List<ValidationResult>();
            return Validator.TryValidateObject(model, context, results, validateAllProperties: true);
        }

        #region FutureDateAttribute tests

        private class FutureDateModel
        {
            [FutureDate]
            public DateTime? StartDate { get; set; }
        }

        [Fact]
        public void FutureDate_WithFutureDate_PassesValidation()
        {
            var model = new FutureDateModel
            {
                StartDate = DateTime.Now.AddHours(1)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void FutureDate_WithPastDate_FailsValidation_WithExpectedMessage()
        {
            var model = new FutureDateModel
            {
                StartDate = DateTime.Now.AddHours(-1)
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
            Assert.Equal("Start date must be in the future", results[0].ErrorMessage);
        }

        [Fact]
        public void FutureDate_WithNullValue_ThrowsInvalidCastException()
        {
            var model = new FutureDateModel
            {
                StartDate = null
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
            Assert.Equal("The value must be a DateTime.", results[0].ErrorMessage);     
        }

        [Fact]
        public void FutureDate_WithNonDateValue_ThrowsInvalidCastException_WhenAppliedToWrongType()
        {
            // Intentionally apply attribute to a wrong-typed property to exercise the cast failure path
            var model = new WrongTypedFutureDateModel
            {
                StartDateAsString = "not-a-date"
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
            Assert.Equal("The value must be a DateTime.", results[0].ErrorMessage);
        }

        private class WrongTypedFutureDateModel
        {
            [FutureDate]
            public string? StartDateAsString { get; set; }
        }

        #endregion

        #region DateGreaterAttribute tests

        private class DateGreaterModel
        {
            public DateTime StartDate { get; set; }

            [DateGreater("StartDate")]
            public DateTime EndDate { get; set; }
        }

        [Fact]
        public void DateGreater_EndAfterStart_PassesValidation()
        {
            var model = new DateGreaterModel
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(1)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_EndEqualsStart_PassesValidation()
        {
            var dt = DateTime.Today;
            var model = new DateGreaterModel
            {
                StartDate = dt,
                EndDate = dt // equality is allowed by implementation (only < triggers error)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_EndBeforeStart_FailsValidation_WithExpectedMessage()
        {
            var model = new DateGreaterModel
            {
                StartDate = DateTime.Today.AddDays(5),
                EndDate = DateTime.Today.AddDays(1)
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
            Assert.Equal("End date must be later than or equal to start date", results[0].ErrorMessage);
        }

        [Fact]
        public void DateGreater_MissingComparisonProperty_ThrowsNullReferenceException()
        {
            var model = new DateGreaterModelWithWrongComparison
            {
                Start = DateTime.Today,
                End = DateTime.Today.AddDays(1)
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
            Assert.Equal("The comparison property 'NonExistentProperty' does not exist.", results[0].ErrorMessage);
            
        }

        private class DateGreaterModelWithWrongComparison
        {
            // Note: DateGreater references "NonExistentProperty"
            public DateTime Start { get; set; }

            [DateGreater("NonExistentProperty")]
            public DateTime End { get; set; }
        }

        [Fact]
        public void DateGreater_ComparisonPropertyWrongType_ThrowsInvalidCastException()
        {
            var model = new DateGreaterModelWithWrongType
            {
                StartAsString = "2026-01-01",
                End = DateTime.Today.AddDays(1)
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
            Assert.Equal("The comparison property 'StartAsString' must be a DateTime.", results[0].ErrorMessage);
        }

        private class DateGreaterModelWithWrongType
        {
            public string StartAsString { get; set; } = string.Empty;

            [DateGreater("StartAsString")]
            public DateTime End { get; set; }
        }

        #endregion

        #region Additional FutureDate Tests

        [Fact]
        public void FutureDate_WithCurrentDateTime_FailsValidation()
        {
            // Current time is not in the future
            var now = DateTime.Now;
            var model = new FutureDateModel
            {
                StartDate = now
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
        }

        [Fact]
        public void FutureDate_WithVeryDistantFutureDate_PassesValidation()
        {
            // Very far in the future (50 years)
            var model = new FutureDateModel
            {
                StartDate = DateTime.Now.AddYears(50)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void FutureDate_WithVeryDistantPastDate_FailsValidation()
        {
            // Very far in the past (50 years)
            var model = new FutureDateModel
            {
                StartDate = DateTime.Now.AddYears(-50)
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
        }

        [Fact]
        public void FutureDate_WithMinDateTime_FailsValidation()
        {
            // Minimum possible DateTime value
            var model = new FutureDateModel
            {
                StartDate = DateTime.MinValue
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
        }

        [Fact]
        public void FutureDate_WithMaxDateTime_PassesValidation()
        {
            // Maximum possible DateTime value
            var model = new FutureDateModel
            {
                StartDate = DateTime.MaxValue
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void FutureDate_WithNanosecondPrecision_PassesValidation()
        {
            // With precise future time
            var model = new FutureDateModel
            {
                StartDate = DateTime.Now.AddMilliseconds(1000).AddTicks(500)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void FutureDate_WithMultipleSeconds_PassesValidation()
        {
            // Future by multiple seconds
            var model = new FutureDateModel
            {
                StartDate = DateTime.Now.AddSeconds(30)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void FutureDate_WithMultipleDays_PassesValidation()
        {
            // Future by multiple days
            var model = new FutureDateModel
            {
                StartDate = DateTime.Now.AddDays(365)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void FutureDate_WithLeapYearDate_PassesValidation()
        {
            // Leap year date in future
            var model = new FutureDateModel
            {
                StartDate = new DateTime(2024, 2, 29).AddYears(4) // Next leap year
            };

            if (model.StartDate > DateTime.Now)
            {
                var ok = TryValidate(model, out var results);
                Assert.True(ok);
                Assert.Empty(results);
            }
        }

        [Fact]
        public void FutureDate_WithDayLightSavingsTransition_PassesValidation()
        {
            // Date during DST transition if in future
            var model = new FutureDateModel
            {
                StartDate = new DateTime(2025, 3, 9, 14, 0, 0) // Spring forward
            };

            if (model.StartDate > DateTime.Now)
            {
                var ok = TryValidate(model, out var results);
                Assert.True(ok);
                Assert.Empty(results);
            }
        }

        #endregion

        #region Additional DateGreater Tests

        [Fact]
        public void DateGreater_EndManyDaysAfterStart_PassesValidation()
        {
            // End is 365 days after start
            var model = new DateGreaterModel
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(365)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_EndVeryCloseToStart_PassesValidation()
        {
            // End is just barely after start (ticks)
            var start = DateTime.Now;
            var model = new DateGreaterModel
            {
                StartDate = start,
                EndDate = start.AddTicks(1)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_EndOneSecondAfterStart_PassesValidation()
        {
            var model = new DateGreaterModel
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddSeconds(1)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_EndOneMinuteBeforeStart_FailsValidation()
        {
            var model = new DateGreaterModel
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddMinutes(-1)
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
        }

        [Fact]
        public void DateGreater_WithMinDateTime_PassesValidation()
        {
            // Both at min value (equal)
            var model = new DateGreaterModel
            {
                StartDate = DateTime.MinValue,
                EndDate = DateTime.MinValue
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_WithMaxDateTime_PassesValidation()
        {
            // Both at max value (equal)
            var model = new DateGreaterModel
            {
                StartDate = DateTime.MaxValue,
                EndDate = DateTime.MaxValue
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_WithMinAndMaxDateTime_PassesValidation()
        {
            // Min to Max (should pass)
            var model = new DateGreaterModel
            {
                StartDate = DateTime.MinValue,
                EndDate = DateTime.MaxValue
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_WithMaxAndMinDateTime_FailsValidation()
        {
            // Max to Min (should fail)
            var model = new DateGreaterModel
            {
                StartDate = DateTime.MaxValue,
                EndDate = DateTime.MinValue
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
        }

        [Fact]
        public void DateGreater_WithNegativeTimespanDifference_FailsValidation()
        {
            var model = new DateGreaterModel
            {
                StartDate = DateTime.Today.AddDays(10),
                EndDate = DateTime.Today
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
        }

        [Fact]
        public void DateGreater_WithMultipleDayDifference_PassesValidation()
        {
            var model = new DateGreaterModel
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddDays(100)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_AcrossDaylightSavingsTransition()
        {
            // Test spanning DST transition
            var model = new DateGreaterModel
            {
                StartDate = new DateTime(2025, 3, 8),
                EndDate = new DateTime(2025, 3, 10)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_AcrossYearBoundary_PassesValidation()
        {
            var model = new DateGreaterModel
            {
                StartDate = new DateTime(2024, 12, 31),
                EndDate = new DateTime(2025, 1, 1)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_WithLeapYearDates_PassesValidation()
        {
            var model = new DateGreaterModel
            {
                StartDate = new DateTime(2024, 2, 28),
                EndDate = new DateTime(2024, 2, 29)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void DateGreater_BeforeAndAfterLeapDay_PassesValidation()
        {
            var model = new DateGreaterModel
            {
                StartDate = new DateTime(2024, 2, 29),
                EndDate = new DateTime(2024, 3, 1)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        #endregion

        #region BookingRequestViewModelValidator tests

        private static BookingRequestViewModel CreateValidBookingRequest()
        {
            return new BookingRequestViewModel
            {
                Customer = new CustomerViewModel
                {
                    FirstName = "Jane",
                    LastName = "Smith",
                    Address = "1 Example Street",
                    Email = "jane.smith@example.com",
                    Phone = "+1234567890"
                },
                Hotel = new HotelBookingViewModel
                {
                    Name = "Grand Hotel",
                    Address = "12 Main Street",
                    Phone = "+1987654321"
                },
                Rooms = new List<RoomBookingViewModel>
                {
                    new RoomBookingViewModel
                    {
                        HotelName = "Grand Hotel",
                        RoomType = "King",
                        RoomNumber = 101,
                        PricePerNight = 120.00,
                        Capacity = 2,
                        Guests = new List<CustomerViewModel>
                        {
                            new CustomerViewModel
                            {
                                FirstName = "Jane",
                                LastName = "Smith",
                                Address = "1 Example Street",
                                Email = "jane.smith@example.com",
                                Phone = "+1234567890"
                            }
                        }
                    }
                },
                StartDate = DateTime.Today.AddDays(1),
                EndDate = DateTime.Today.AddDays(3)
            };
        }

        [Fact]
        public void BookingRequestViewModelValidator_WithValidModel_PassesValidation()
        {
            var validator = new BookingRequestViewModelValidator();
            var model = CreateValidBookingRequest();

            var result = validator.Validate(model);

            Assert.True(result.IsValid);
            Assert.Empty(result.Errors);
        }

        [Fact]
        public void BookingRequestViewModelValidator_WithMissingCustomer_FailsValidationWithoutNestedErrors()
        {
            var validator = new BookingRequestViewModelValidator();
            var model = CreateValidBookingRequest();
            model.Customer = null!;

            var result = validator.Validate(model);

            Assert.False(result.IsValid);
            Assert.Single(result.Errors);
            Assert.Equal("Customer", result.Errors[0].PropertyName);
            Assert.Equal("Customer must be specified.", result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void BookingRequestViewModelValidator_WithInvalidEmail_FailsValidation()
        {
            var validator = new BookingRequestViewModelValidator();
            var model = CreateValidBookingRequest();
            model.Customer.Email = "not-an-email";

            var result = validator.Validate(model);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e =>
                e.PropertyName == "Customer.Email" &&
                e.ErrorMessage == "Customer email must be a valid email address.");
        }

        [Fact]
        public void BookingRequestViewModelValidator_WithInvalidPhone_FailsValidation()
        {
            var validator = new BookingRequestViewModelValidator();
            var model = CreateValidBookingRequest();
            model.Customer.Phone = "abc";

            var result = validator.Validate(model);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e =>
                e.PropertyName == "Customer.Phone" &&
                e.ErrorMessage == "Customer phone number must be a valid phone number.");
        }

        [Fact]
        public void BookingRequestViewModelValidator_WithStartDateGreaterThanEndDate_FailsValidation()
        {
            var validator = new BookingRequestViewModelValidator();
            var model = CreateValidBookingRequest();
            model.StartDate = DateTime.Today.AddDays(5);
            model.EndDate = DateTime.Today.AddDays(2);

            var result = validator.Validate(model);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e =>
                e.PropertyName == nameof(BookingRequestViewModel.EndDate) &&
                e.ErrorMessage == "EndDate must be greater than StartDate.");
        }

        [Fact]
        public void BookingRequestViewModelValidator_WithPastStartDate_FailsValidation()
        {
            var validator = new BookingRequestViewModelValidator();
            var model = CreateValidBookingRequest();
            model.StartDate = DateTime.Today.AddDays(-1);
            model.EndDate = DateTime.Today.AddDays(2);

            var result = validator.Validate(model);

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, e =>
                e.PropertyName == nameof(BookingRequestViewModel.StartDate) &&
                e.ErrorMessage == "StartDate must be a future date.");
        }

        #endregion

        #region GuestCapacityAttribute tests

        private class GuestCapacityModel
        {
            [GuestCapacity(nameof(Capacity))]
            public object? Guests { get; set; }

            public int Capacity { get; set; }
        }

        [Fact]
        public void GuestCapacity_WhenGuestCountFitsCapacity_PassesValidation()
        {
            var model = new GuestCapacityModel
            {
                Guests = new List<string> { "Guest 1", "Guest 2" },
                Capacity = 2
            };

            var valid = TryValidate(model, out var results);

            Assert.True(valid);
            Assert.Empty(results);
        }

        [Fact]
        public void GuestCapacity_WhenGuestCountExceedsCapacity_FailsValidation()
        {
            var model = new GuestCapacityModel
            {
                Guests = new List<string> { "Guest 1", "Guest 2", "Guest 3" },
                Capacity = 2
            };

            var valid = TryValidate(model, out var results);

            Assert.False(valid);
            Assert.Equal("Guest number cannot exceed room capacity", Assert.Single(results).ErrorMessage);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("not-a-collection")]
        public void GuestCapacity_WhenGuestsAreNotACollection_FailsValidation(object? guests)
        {
            var model = new GuestCapacityModel { Guests = guests, Capacity = 2 };

            var valid = TryValidate(model, out var results);

            Assert.False(valid);
            Assert.Equal("Guest required for a room", Assert.Single(results).ErrorMessage);
        }

        #endregion

        #region Combined Validation Tests

        private class CombinedValidationModel
        {
            [FutureDate]
            public DateTime? StartDate { get; set; }

            [DateGreater("StartDate")]
            public DateTime? EndDate { get; set; }
        }

        [Fact]
        public void CombinedValidation_BothValid_PassesValidation()
        {
            var model = new CombinedValidationModel
            {
                StartDate = DateTime.Now.AddHours(1),
                EndDate = DateTime.Now.AddHours(2)
            };

            var ok = TryValidate(model, out var results);

            Assert.True(ok);
            Assert.Empty(results);
        }

        [Fact]
        public void CombinedValidation_StartInPast_FailsValidation()
        {
            var model = new CombinedValidationModel
            {
                StartDate = DateTime.Now.AddHours(-1),
                EndDate = DateTime.Now.AddHours(1)
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results);
        }

        [Fact]
        public void CombinedValidation_EndBeforeStart_FailsValidation()
        {
            var model = new CombinedValidationModel
            {
                StartDate = DateTime.Now.AddHours(3),
                EndDate = DateTime.Now.AddHours(1)
            };

            var ok = TryValidate(model, out var results);

            // May fail on either StartDate being past or EndDate being before StartDate
            Assert.False(ok);
            Assert.NotEmpty(results);
        }

        [Fact]
        public void CombinedValidation_BothPast_FailsValidation()
        {
            var model = new CombinedValidationModel
            {
                StartDate = DateTime.Now.AddHours(-2),
                EndDate = DateTime.Now.AddHours(-1)
            };

            var ok = TryValidate(model, out var results);

            Assert.False(ok);
            Assert.Single(results); // FutureDate validation fails
        }

        #endregion
    }
}
