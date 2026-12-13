using Azure.Core.Serialization;
using DeveloperChallenge;
using DeveloperChallenge.ViewModels;
using ExistingBookingFunctions;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Collections.Specialized;
using System.Net;
using System.Security.Claims;
using System.Text;

namespace HotelsApiUnitTests;

public class ExistingBookingFunctionsTests
{
    private static ExistingBookingsFunction CreateFunction(Mock<IBookingService>? bookingService = null)
    {
        bookingService ??= new Mock<IBookingService>();
        return new ExistingBookingsFunction(NullLogger<ExistingBookingsFunction>.Instance, bookingService.Object);
    }

    private static TestHttpRequestData CreateRequest(string? bookingReference = null)
    {
        var context = new Mock<FunctionContext>();
        context.SetupGet(c => c.InstanceServices)
            .Returns(CreateServiceProvider());

        var query = new NameValueCollection();
        if (!string.IsNullOrWhiteSpace(bookingReference))
        {
            query["BookingReference"] = bookingReference;
        }

        return new TestHttpRequestData(context.Object, query: query);
    }

    private static Microsoft.Extensions.DependencyInjection.ServiceProvider CreateServiceProvider()
    {
        return new ServiceCollection()
            .AddOptions<WorkerOptions>()
            .Configure(options => options.Serializer = new JsonObjectSerializer())
            .Services
            .BuildServiceProvider();
    }

    [Fact]
    public async Task GetExistingBooking_WhenReferenceIsMissing_ReturnsBadRequest()
    {
        var function = CreateFunction();
        var request = CreateRequest();

        var result = await function.GetExistingBooking(request);

        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains("Please provide a booking reference in the query string.", body);
    }

    [Fact]
    public async Task GetExistingBooking_WhenBookingExists_ReturnsOkWithBooking()
    {
        var bookingReference = "ABCDEFGH1234567";
        var expected = new BookingResponseViewModel
        {
            BookingReference = bookingReference,
            CustomerName = "Jane Doe",
            TotalPrice = 249.99,
            RoomBookings = new List<RoomBookingResponseViewModel>
            {
                new()
                {
                    HotelName = "Grand Hotel",
                    RoomNumber = "101",
                    StartDate = DateTime.Today.AddDays(2),
                    EndDate = DateTime.Today.AddDays(4),
                    Guests = new List<string> { "Jane Doe" }
                }
            }
        };

        var bookingService = new Mock<IBookingService>();
        bookingService
            .Setup(s => s.GetBookingByReference(bookingReference))
            .ReturnsAsync(expected);

        var function = CreateFunction(bookingService);
        var request = CreateRequest(bookingReference);

        var result = await function.GetExistingBooking(request);

        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains(bookingReference, body);
        Assert.Contains("Jane Doe", body);
        Assert.Contains("Grand Hotel", body);
    }

    [Fact]
    public async Task GetExistingBooking_WhenBookingDoesNotExist_ReturnsNotFound()
    {
        var bookingReference = "BOOKINGNOTFOUND";
        var bookingService = new Mock<IBookingService>();
        bookingService
            .Setup(s => s.GetBookingByReference(bookingReference))
            .ReturnsAsync(new BookingResponseViewModel { RoomBookings = new List<RoomBookingResponseViewModel>() });

        var function = CreateFunction(bookingService);
        var request = CreateRequest(bookingReference);

        var result = await function.GetExistingBooking(request);

        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains("Booking not found for reference: BOOKINGNOTFOUND", body);
    }

    [Fact]
    public async Task GetExistingBooking_WhenServiceThrowsArgumentException_ReturnsBadRequest()
    {
        var bookingReference = "BADREF";
        var bookingService = new Mock<IBookingService>();
        bookingService
            .Setup(s => s.GetBookingByReference(bookingReference))
            .ThrowsAsync(new ArgumentException("booking reference is invalid"));

        var function = CreateFunction(bookingService);
        var request = CreateRequest(bookingReference);

        var result = await function.GetExistingBooking(request);

        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains("booking reference is invalid", body);
    }

    [Fact]
    public async Task GetExistingBooking_WhenRoomBookingsAreNull_ReturnsNotFound()
    {
        const string bookingReference = "NULLROOMSTESTING";
        var bookingService = new Mock<IBookingService>();
        bookingService
            .Setup(s => s.GetBookingByReference(bookingReference))
            .ReturnsAsync(new BookingResponseViewModel { RoomBookings = null! });
        var function = CreateFunction(bookingService);

        var result = await function.GetExistingBooking(CreateRequest(bookingReference));

        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        result.Body.Position = 0;
        Assert.Equal(
            $"Booking not found for reference: {bookingReference}",
            await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync());
        bookingService.Verify(s => s.GetBookingByReference(bookingReference), Times.Once);
    }

    [Fact]
    public async Task GetExistingBooking_WhenServiceThrowsUnexpectedException_PropagatesException()
    {
        const string bookingReference = "SERVICE-ERROR";
        var bookingService = new Mock<IBookingService>();
        bookingService
            .Setup(s => s.GetBookingByReference(bookingReference))
            .ThrowsAsync(new InvalidOperationException("lookup failed"));
        var function = CreateFunction(bookingService);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => function.GetExistingBooking(CreateRequest(bookingReference)));

        bookingService.Verify(s => s.GetBookingByReference(bookingReference), Times.Once);
    }

    private sealed class TestHttpRequestData : HttpRequestData
    {
        private readonly HttpResponseData _response;

        public TestHttpRequestData(FunctionContext functionContext, NameValueCollection query)
            : base(functionContext)
        {
            Query = query;
            Body = new MemoryStream();
            Headers = new HttpHeadersCollection();
            Url = new Uri("https://localhost/api/existing-booking");
            _response = new TestHttpResponseData(functionContext);
        }

        public override Stream Body { get; }
        public override HttpHeadersCollection Headers { get; }
        public override IReadOnlyCollection<IHttpCookie> Cookies { get; } = Array.Empty<IHttpCookie>();
        public override Uri Url { get; }
        public override IEnumerable<ClaimsIdentity> Identities { get; } = Array.Empty<ClaimsIdentity>();
        public override string Method => "GET";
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
        public override void Append(string name, string value)
        {
        }

        public override void Append(IHttpCookie cookie)
        {
        }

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
