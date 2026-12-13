using DeveloperChallenge;
using DeveloperChallenge.Validators;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;

namespace ExistingBookingFunctions;

public class ExistingBookingsFunction
{
    private readonly ILogger<ExistingBookingsFunction> _logger;
    private readonly IBookingService bookingService;
    public ExistingBookingsFunction(ILogger<ExistingBookingsFunction> logger, IBookingService _bookingService)
    {
        _logger = logger;
        bookingService = _bookingService;
    }

    [Function("GetExistingBooking")]
    public async Task<HttpResponseData> GetExistingBooking([HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequestData req)
    {
        _logger.LogInformation("C# HTTP trigger GetExistingBooking function processed a request.");
        string? BookingReference = req.Query["BookingReference"];
        if (string.IsNullOrEmpty(BookingReference))
        {
            var response = req.CreateResponse(HttpStatusCode.BadRequest);
            await response.WriteStringAsync("Please provide a booking reference in the query string.");
            return response;
        }

        try
        {
            var result =  await bookingService.GetBookingByReference(BookingReference);

            if (string.IsNullOrEmpty(BookingReference)
                || BookingReference.Length < ValidationValues.MinReferenceLength
                || BookingReference.Length > ValidationValues.MaxReferenceLength)
            {
                return req.CreateResponse(HttpStatusCode.BadRequest);
            }
            HttpStatusCode httpStatusCode;
            if (result.RoomBookings == null || result.RoomBookings.Count == 0)
                httpStatusCode = HttpStatusCode.NotFound;
            else
                httpStatusCode = HttpStatusCode.OK;
            var response = req.CreateResponse(httpStatusCode);
            if (httpStatusCode == HttpStatusCode.NotFound)
            {
                await response.WriteStringAsync($"Booking not found for reference: {BookingReference}");
            }
            else
            {
                await response.WriteAsJsonAsync(result);
            }
            return response;
        }
        catch (ArgumentException ex)
        {
            var response = req.CreateResponse(HttpStatusCode.BadRequest);
            await response.WriteStringAsync(ex.Message);
            return response;
        }

    }
}