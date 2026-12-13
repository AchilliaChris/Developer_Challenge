using Azure.Core.Serialization;
using DataAccess;
using DeveloperChallenge;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Collections.Specialized;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace HotelsApiIntegrationTests;

internal static class FunctionTestSupport
{
    private const string SqidsAlphabet = "2pKB0eLxIhfd5GMH3qQREN9XaVPl7bUDtzZFoAjiwv6WgYumrcJ14yCnskT8SO";

    public static HotelsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<HotelsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new HotelsDbContext(options);
    }

    public static Hotel SeedHotel(HotelsDbContext context, string name = "Grand Hotel")
    {
        var hotel = new Hotel
        {
            Name = name,
            Address = "123 Main St",
            Phone = "+1 555 111 2222",
            Rooms = new List<Room>()
        };
        hotel.Rooms.Add(new Room
        {
            RoomNumber = 101,
            RoomTypeId = 1,
            PricePerNight = 150,
            Capacity = 2,
            RoomBookings = new List<RoomBooking>(),
            Hotel = hotel
        });
        context.Hotels.Add(hotel);
        context.SaveChanges();
        return hotel;
    }

    public static HotelService CreateHotelService(HotelsDbContext context) =>
        new(context, new RoomBookingService(), NullLogger<HotelService>.Instance);

    public static BookingService CreateBookingService(HotelsDbContext context) =>
        new(new Sqids.SqidsEncoder<int>(new() { Alphabet = SqidsAlphabet, MinLength = 8 }),
            context,
            NullLogger<BookingService>.Instance,
            new RoomBookingService());

    public static HttpRequestData CreateRequest(
        string method,
        IReadOnlyDictionary<string, string>? query = null,
        string? body = null)
    {
        var context = new Mock<FunctionContext>();
        context.SetupGet(functionContext => functionContext.InstanceServices)
            .Returns(new ServiceCollection()
                .AddOptions<WorkerOptions>()
                .Configure(options => options.Serializer = new JsonObjectSerializer())
                .Services
                .BuildServiceProvider());

        var queryCollection = new NameValueCollection();
        if (query is not null)
        {
            foreach (var item in query)
            {
                queryCollection[item.Key] = item.Value;
            }
        }

        return new TestHttpRequestData(context.Object, method, queryCollection, body);
    }

    private static readonly JsonSerializerOptions s_writeOptions = new(JsonSerializerDefaults.Web);

    public static async Task<T?> ReadJsonAsync<T>(HttpResponseData response)
    {
        response.Body.Position = 0;
        return await JsonSerializer.DeserializeAsync<T>(response.Body, s_writeOptions);
    }

    public static async Task<string> ReadBodyAsync(HttpResponseData response)
    {
        response.Body.Position = 0;
        return await new StreamReader(response.Body, Encoding.UTF8).ReadToEndAsync();
    }

    private sealed class TestHttpRequestData : HttpRequestData
    {
        private readonly HttpResponseData _response;

        public TestHttpRequestData(FunctionContext functionContext, string method, NameValueCollection query, string? body)
            : base(functionContext)
        {
            Method = method;
            Query = query;
            Url = new Uri("https://localhost/api");
            Body = new MemoryStream(body is null ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(body));
            Headers = new HttpHeadersCollection();
            _response = new TestHttpResponseData(functionContext);
        }

        public override Stream Body { get; }
        public override HttpHeadersCollection Headers { get; }
        public override IReadOnlyCollection<IHttpCookie> Cookies { get; } = Array.Empty<IHttpCookie>();
        public override Uri Url { get; }
        public override IEnumerable<ClaimsIdentity> Identities { get; } = Array.Empty<ClaimsIdentity>();
        public override string Method { get; }
        public override NameValueCollection Query { get; }
        public override HttpResponseData CreateResponse() => _response;
    }

    private sealed class TestHttpResponseData : HttpResponseData
    {
        public TestHttpResponseData(FunctionContext functionContext)
            : base(functionContext)
        {
            Body = new MemoryStream();
            Cookies = new TestHttpCookies();
            Headers = new HttpHeadersCollection();
        }

        public override HttpStatusCode StatusCode { get; set; }
        public override HttpHeadersCollection Headers { get; set; }
        public override Stream Body { get; set; }
        public override HttpCookies Cookies { get; }
    }

    private sealed class TestHttpCookies : HttpCookies
    {
        public override void Append(string name, string value) { }
        public override void Append(IHttpCookie cookie) { }
        public override IHttpCookie CreateNew() => new TestHttpCookie();
    }

    private sealed class TestHttpCookie : IHttpCookie
    {
        public string Domain { get; set; } = string.Empty;
        public DateTimeOffset? Expires { get; set; }
        public bool? HttpOnly { get; set; }
        public double? MaxAge { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public SameSite SameSite { get; set; }
        public bool? Secure { get; set; }
        public string Value { get; set; } = string.Empty;
    }
}
