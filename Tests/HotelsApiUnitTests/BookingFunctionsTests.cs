using Azure.Core.Serialization;
using BookingFunctions;
using DataAccess;
using DeveloperChallenge;
using DeveloperChallenge.Validators;
using DeveloperChallenge.ViewModels;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Collections.Specialized;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace HotelsApiUnitTests;

public class BookingFunctionsTests
{
    private static AvailableHotelRooms CreateAvailableHotelRoomsFunction(Mock<IHotelService>? hotelService = null)
    {
        hotelService ??= new Mock<IHotelService>();
        return new AvailableHotelRooms(NullLogger<AvailableHotelRooms>.Instance, hotelService.Object);
    }

    private static BookRoom CreateBookingFunction(Mock<IBookingService>? bookingService = null)
    {
        bookingService ??= new Mock<IBookingService>();
        return new BookRoom(NullLogger<BookRoom>.Instance, bookingService.Object, new BookingRequestViewModelValidator());
    }

    private static TestHttpRequestData CreateAvailableRoomsRequest(string? startDate = null, string? endDate = null, string? numberOfGuests = null)
    {
        var context = new Mock<FunctionContext>();
        context.SetupGet(c => c.InstanceServices)
            .Returns(CreateServiceProvider());

        var query = new NameValueCollection();
        if (!string.IsNullOrEmpty(startDate)) query["startDate"] = startDate;
        if (!string.IsNullOrEmpty(endDate)) query["endDate"] = endDate;
        if (!string.IsNullOrEmpty(numberOfGuests)) query["numberOfGuests"] = numberOfGuests;

        return new TestHttpRequestData(context.Object, method: "GET", query: query);
    }

    private static TestHttpRequestData CreateBookingRequest(BookingRequestViewModel? bookingRequest = null)
    {
        var context = new Mock<FunctionContext>();
        context.SetupGet(c => c.InstanceServices)
            .Returns(CreateServiceProvider());

        var body = bookingRequest is null
            ? "null"
            : JsonSerializer.Serialize(bookingRequest);

        return new TestHttpRequestData(context.Object, method: "POST", bodyText: body);
    }

    private static Microsoft.Extensions.DependencyInjection.ServiceProvider CreateServiceProvider()
    {
        return new ServiceCollection()
            .AddOptions<WorkerOptions>()
            .Configure(options => options.Serializer = new JsonObjectSerializer())
            .Services
            .BuildServiceProvider();
    }

    private static BookingRequestViewModel CreateValidBookingRequest()
    {
        var startDate = DateTime.Today.AddDays(2);
        var endDate = DateTime.Today.AddDays(4);

        return new BookingRequestViewModel
        {
            Customer = new CustomerViewModel
            {
                FirstName = "Alice",
                LastName = "Smith",
                Email = "alice@example.com",
                Phone = "+1 (555) 123-4567",
                Address = "123 Main St"
            },
            Hotel = new HotelBookingViewModel
            {
                Name = "Grand Hotel",
                Address = "123 Main St",
                Phone = "+1 555 111 2222"
            },
            Rooms = new List<RoomBookingViewModel>
            {
                new()
                {
                    HotelName = "Grand Hotel",
                    RoomType = "Double",
                    RoomNumber = 101,
                    PricePerNight = 150,
                    Capacity = 2,
                    Guests = new List<CustomerViewModel>
                    {
                        new() { FirstName = "Alice", LastName = "Smith", Email = "alice@example.com", Phone = "+1 (555) 123-4567" },
                        new() { FirstName = "Bob", LastName = "Smith", Email = "bob@example.com", Phone = "+1 (555) 765-4321" }
                    }
                }
            },
            StartDate = startDate,
            EndDate = endDate
        };
    }

    [Fact]
    public async Task GetAvailableHotelRooms_WhenQueryIsValid_ReturnsOkWithMappedHotels()
    {
        var hotelService = new Mock<IHotelService>();
        hotelService
            .Setup(s => s.GetAvailableHotelRooms(DateTime.Today.AddDays(1), DateTime.Today.AddDays(3), 2))
            .ReturnsAsync(new List<Hotel>
            {
                new() { HotelId = 1, Name = "Grand Hotel", Address = "1 Main St", Phone = "111", Rooms = new List<Room>() },
                new() { HotelId = 2, Name = "Ocean View", Address = "2 Bay Ave", Phone = "222", Rooms = new List<Room>() }
            });

        var function = CreateAvailableHotelRoomsFunction(hotelService);
        var request = CreateAvailableRoomsRequest(startDate: DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"), endDate: DateTime.Today.AddDays(3).ToString("yyyy-MM-dd"), numberOfGuests: "2");

        var result = await function.GetAvailableHotelRooms(request);

        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains("Grand Hotel", body);
        Assert.Contains("Ocean View", body);
    }

    [Fact]
    public async Task GetAvailableHotelRooms_WhenQueryIsValid_PassesParsedValuesToService()
    {
        var startDate = DateTime.Today.AddDays(10);
        var endDate = startDate.AddDays(2);
        var hotelService = new Mock<IHotelService>();
        hotelService
            .Setup(s => s.GetAvailableHotelRooms(startDate, endDate, 3))
            .ReturnsAsync(new List<Hotel>());
        var function = CreateAvailableHotelRoomsFunction(hotelService);
        var request = CreateAvailableRoomsRequest(
            startDate.ToString("yyyy-MM-dd"),
            endDate.ToString("yyyy-MM-dd"),
            "3");

        var result = await function.GetAvailableHotelRooms(request);

        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        result.Body.Position = 0;
        Assert.Equal("[]", await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync());
        hotelService.Verify(s => s.GetAvailableHotelRooms(startDate, endDate, 3), Times.Once);
    }

    [Fact]
    public async Task GetAvailableHotelRooms_WhenRequiredQueryValuesAreMissing_ReturnsBadRequest()
    {
        var hotelService = new Mock<IHotelService>();
        var function = CreateAvailableHotelRoomsFunction(hotelService);
        var request = CreateAvailableRoomsRequest(startDate: DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"));

        var result = await function.GetAvailableHotelRooms(request);

        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains("Please provide startDate, endDate, and numberOfGuests", body);
        hotelService.Verify(s => s.GetAvailableHotelRooms(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int>()), Times.Never);
    }

    [Theory]
    [InlineData("not-a-date", "2")]
    [InlineData("2026-11-20", "not-a-number")]
    public async Task GetAvailableHotelRooms_WhenQueryValuesHaveInvalidFormat_ReturnsBadRequest(string startDate, string numberOfGuests)
    {
        var hotelService = new Mock<IHotelService>();
        var function = CreateAvailableHotelRoomsFunction(hotelService);
        var request = CreateAvailableRoomsRequest(startDate, DateTime.Today.AddDays(3).ToString("yyyy-MM-dd"), numberOfGuests);

        var result = await function.GetAvailableHotelRooms(request);

        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Equal("Invalid date or number format.", body);
        hotelService.Verify(s => s.GetAvailableHotelRooms(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Booking_WhenRequestBodyIsNull_ReturnsBadRequest()
    {
        var function = CreateBookingFunction();
        var request = CreateBookingRequest();

        var result = await function.Booking(request);

        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains("There was no Booking Request supplied", body);
    }

    [Fact]
    public async Task Booking_WhenRequestIsInvalid_ReturnsBadRequest()
    {
        var function = CreateBookingFunction();
        var request = CreateBookingRequest(new BookingRequestViewModel
        {
            Customer = new CustomerViewModel
            {
                FirstName = "Bad",
                LastName = "Customer",
                Email = "not-an-email",
                Phone = "invalid-phone"
            },
            Hotel = new HotelBookingViewModel { Name = "Grand Hotel" },
            Rooms = new List<RoomBookingViewModel>(),
            StartDate = DateTime.Today.AddDays(1),
            EndDate = DateTime.Today.AddDays(2)
        });

        var result = await function.Booking(request);

        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains("The Booking Request supplied to the booking service contained errors.", body);
    }

    [Fact]
    public async Task Booking_WhenServiceReturnsNullBooking_ReturnsNotFoundWithServiceMessage()
    {
        var bookingService = new Mock<IBookingService>();
        bookingService
            .Setup(s => s.CreateBooking(It.IsAny<BookingRequestViewModel>()))
            .ReturnsAsync((null!, "No booking was created"));
        var function = CreateBookingFunction(bookingService);
        var request = CreateBookingRequest(CreateValidBookingRequest());

        var result = await function.Booking(request);

        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Equal("No booking was created", body);
        bookingService.Verify(s => s.CreateBooking(It.IsAny<BookingRequestViewModel>()), Times.Once);
    }

    [Fact]
    public async Task Booking_WhenServiceReturnsNoRoomBookings_ReturnsNotFoundWithServiceMessage()
    {
        var bookingService = new Mock<IBookingService>();
        bookingService
            .Setup(s => s.CreateBooking(It.IsAny<BookingRequestViewModel>()))
            .ReturnsAsync((new BookingResponseViewModel { RoomBookings = new List<RoomBookingResponseViewModel>() }, "No rooms were booked"));
        var function = CreateBookingFunction(bookingService);
        var request = CreateBookingRequest(CreateValidBookingRequest());

        var result = await function.Booking(request);

        Assert.Equal(HttpStatusCode.NotFound, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Equal("No rooms were booked", body);
        bookingService.Verify(s => s.CreateBooking(It.IsAny<BookingRequestViewModel>()), Times.Once);
    }

    [Fact]
    public async Task Booking_WhenServiceThrowsUnexpectedException_PropagatesException()
    {
        var bookingService = new Mock<IBookingService>();
        bookingService
            .Setup(s => s.CreateBooking(It.IsAny<BookingRequestViewModel>()))
            .ThrowsAsync(new InvalidOperationException("booking failed"));
        var function = CreateBookingFunction(bookingService);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => function.Booking(CreateBookingRequest(CreateValidBookingRequest())));

        bookingService.Verify(s => s.CreateBooking(It.IsAny<BookingRequestViewModel>()), Times.Once);
    }

    [Fact]
    public async Task Booking_WhenRequestIsValid_ReturnsOkWithBookingResponse()
    {
        var bookingRequest = CreateValidBookingRequest();
        var bookingResponse = new BookingResponseViewModel
        {
            BookingReference = "BR-42",
            CustomerName = "Alice Smith",
            TotalPrice = 300,
            RoomBookings = new List<RoomBookingResponseViewModel>
            {
                new()
                {
                    HotelName = "Grand Hotel",
                    RoomNumber = "101",
                    StartDate = bookingRequest.StartDate,
                    EndDate = bookingRequest.EndDate,
                    Guests = new List<string> { "Alice Smith", "Bob Smith" }
                }
            }
        };

        var bookingService = new Mock<IBookingService>();
        bookingService
            .Setup(s => s.CreateBooking(It.IsAny<BookingRequestViewModel>()))
            .ReturnsAsync((bookingResponse, "Booking successful"));

        var function = new BookRoom(NullLogger<BookRoom>.Instance, bookingService.Object, new BookingRequestViewModelValidator());
        var request = CreateBookingRequest(bookingRequest);

        var result = await function.Booking(request);

        Assert.Equal(HttpStatusCode.OK, result.StatusCode);
        result.Body.Position = 0;
        var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
        Assert.Contains("BR-42", body);
        Assert.Contains("Grand Hotel", body);
    }

    private sealed class TestHttpRequestData : HttpRequestData
    {
        private readonly HttpResponseData _response;

        public TestHttpRequestData(FunctionContext functionContext, string method, NameValueCollection? query = null, string? bodyText = null)
            : base(functionContext)
        {
            Method = method;
            Query = query ?? new NameValueCollection();
            Body = new MemoryStream(bodyText is null ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(bodyText));
            Headers = new HttpHeadersCollection();
            Url = new Uri("https://localhost/api");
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
