using DeveloperChallenge;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Net;
using DeveloperChallenge.ViewModels;
using DeveloperChallenge.Validators;
using DeveloperChallenge.Mappers;
using Microsoft.Azure.Functions.Worker.Http;
using FluentValidation;
using FluentValidation.Results;

namespace BookingFunctions;

public class BookRoom
{
    private readonly ILogger<BookRoom> _logger;
    private readonly IBookingService bookingService;
    private IValidator<BookingRequestViewModel> validator;
    public BookRoom(ILogger<BookRoom> logger, IBookingService _bookingService, IValidator<BookingRequestViewModel> _validator)
    {
        _logger = logger;
        bookingService = _bookingService;
        validator = _validator;
    }

    [Function("Booking")]
    public async Task<HttpResponseData> Booking([HttpTrigger(AuthorizationLevel.Anonymous,  "post")] HttpRequestData req)
    {
        _logger.LogInformation("C# HTTP trigger Booking function processed a request.");
        var bookingRequest = await req.ReadFromJsonAsync<BookingRequestViewModel>();
        if (bookingRequest == null )
        {
            var errorMessage = "There was no Booking Request supplied to the booking service.";
            var nullResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            nullResponse.WriteString(errorMessage);
            return nullResponse;
        }
        ValidationResult result = await validator.ValidateAsync(bookingRequest);
        if ( !result.IsValid)
        {
            var errorMessage = "The Booking Request supplied to the booking service contained errors." + string.Join(" ", result.Errors.Select(e => e.ErrorMessage));
            var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            badResponse.WriteString(errorMessage);
            return badResponse;
        }
        var bookingResponse = await bookingService.CreateBooking(bookingRequest);
        if (bookingResponse.bookingResponse == null || bookingResponse.bookingResponse.RoomBookings.Count == 0)
        {
            _logger.LogInformation("Booking service returned no results.");
            var notFoundResponse = req.CreateResponse(HttpStatusCode.NotFound);
            notFoundResponse.WriteString(bookingResponse.message);
            return notFoundResponse;
        }
        var response = req.CreateResponse(HttpStatusCode.OK);  
        await response.WriteAsJsonAsync(bookingResponse.bookingResponse);
        return response;
    }
}