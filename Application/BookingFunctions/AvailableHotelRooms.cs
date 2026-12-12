using DeveloperChallenge;
using DeveloperChallenge.Mappers;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;

namespace BookingFunctions;

public class AvailableHotelRooms
{
    private readonly ILogger<AvailableHotelRooms> _logger;
    private readonly IHotelService hotelService;

    public AvailableHotelRooms(ILogger<AvailableHotelRooms> logger, IHotelService _hotelService)
    {
        _logger = logger;
        hotelService = _hotelService;
    }

    [Function("GetAvailableHotelRooms")]
    public async Task<HttpResponseData> GetAvailableHotelRooms([HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequestData req)
    {
        _logger.LogInformation("C# HTTP trigger GetAvailableHotelRooms function processed a request.");
        var startDate = req.Query["startDate"];
        var endDate = req.Query["endDate"];
        var numberOfGuests = req.Query["numberOfGuests"];
        if(startDate is null || endDate is null || numberOfGuests is null)
        {
            var nullResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await nullResponse.WriteStringAsync("Please provide startDate, endDate, and numberOfGuests in the query string.");
            return nullResponse;
        }
        int GuestNumber; DateTime DateStart; DateTime DateEnd;
        if (!int.TryParse(numberOfGuests, out GuestNumber) || !DateTime.TryParse(startDate, out DateStart) || !DateTime.TryParse(endDate, out DateEnd))
        {
            var invalidResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await invalidResponse.WriteStringAsync("Invalid date or number format.");
            return invalidResponse;
        }
        var availableHotels = await hotelService.GetAvailableHotelRooms(DateStart, DateEnd, GuestNumber);
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(availableHotels.Select(hotel => Mapper.MapHotelToHotelViewModel(hotel)).ToArray());
        return response;
    }
}