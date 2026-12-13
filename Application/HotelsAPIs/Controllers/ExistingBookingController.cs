using DeveloperChallenge;
using DeveloperChallenge.Validators;
using DeveloperChallenge.ViewModels;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace HotelsAPIs.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class ExistingBookingController : ControllerBase
    {
        private readonly ILogger<ExistingBookingController> logger;
        private readonly IBookingService bookingService;

        public ExistingBookingController(ILogger<ExistingBookingController> _logger,
            IBookingService _bookingService)
        {
            logger = _logger;
            bookingService = _bookingService;
        }

        [Route("findbooking")]
        [HttpGet(Name = "GetBooking")]
        public async Task<IActionResult> GetBooking(string BookingReference)
        {
            if (string.IsNullOrEmpty(BookingReference)
                || BookingReference.Length < ValidationValues.MinReferenceLength
                || BookingReference.Length > ValidationValues.MaxReferenceLength)
            {
                return BadRequest();
            }
            //  booking retrieval logic here
            var bookingResponse = await bookingService.GetBookingByReference(BookingReference);

            if (bookingResponse.RoomBookings == null || bookingResponse.RoomBookings.Count == 0)
            { 
                return NotFound($"Booking not found for reference: {BookingReference}");
            }
            else
            {
                return Ok (bookingResponse);
            }
            
        }
    }
}
