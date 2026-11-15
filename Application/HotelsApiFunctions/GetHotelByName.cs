using DeveloperChallenge;
using DeveloperChallenge.Mappers;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Net;

namespace HotelsApiFunctions
{
    public class HotelsApi
    {
        private readonly ILogger _logger;
        private readonly IHotelService hotelService;

        public HotelsApi(IHotelService _hotelService,  ILoggerFactory loggerFactory)
        {
            _logger = loggerFactory.CreateLogger<HotelsApi>();
            hotelService = _hotelService;
        }

        [Function("GetHotelByName")]
        public async Task<HttpResponseData> GetHotelByName([HttpTrigger(AuthorizationLevel.Anonymous, "get")] HttpRequestData req)
        {
            _logger.LogInformation("C# HTTP trigger function GetHotelByName() processed a request.");
            var name = req.Query["name"];
            if(string.IsNullOrEmpty(name))
            {
                var response = req.CreateResponse(HttpStatusCode.BadRequest);
                response.WriteString("Please provide a hotel name in the query string.");
                return response;
            }

            try
            {
                var hotel = await hotelService.GetHotelByName(name);
                var result = hotel.Select(hotel => Mapper.MapHotelToHotelViewModel(hotel)).ToArray();
                var response = req.CreateResponse(HttpStatusCode.OK);
                await response.WriteAsJsonAsync(result);
                return response;
            }
            catch (ArgumentException ex)
            {
                var response = req.CreateResponse(HttpStatusCode.BadRequest);
                response.WriteString(ex.Message);
                return response;
            }
            

            
        }
    }
}
