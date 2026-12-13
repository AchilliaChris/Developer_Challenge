using BookingFunctions;
using DataAccess;
using DeveloperChallenge.Validators;
using DeveloperChallenge.ViewModels;
using ExistingBookingFunctions;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using System.Text.Json;
using HotelsApi = HotelsApiFunctions.HotelsApi;

namespace HotelsApiIntegrationTests;

[Collection("Sequential")]
public class HotelsApiFunctionsIntegrationTests
{
    [Fact]
    public async Task GetHotelByName_ReturnsHotelFromDatabase()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        FunctionTestSupport.SeedHotel(context);
        var function = new HotelsApi(FunctionTestSupport.CreateHotelService(context), NullLoggerFactory.Instance);
        var request = FunctionTestSupport.CreateRequest("GET", new Dictionary<string, string> { ["name"] = "Grand Hotel" });

        var response = await function.GetHotelByName(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var hotels = await FunctionTestSupport.ReadJsonAsync<HotelViewModel[]>(response);
        Assert.NotNull(hotels);
        var hotel = Assert.Single(hotels);
        Assert.Equal("Grand Hotel", hotel.Name);
    }

    [Fact]
    public async Task GetHotelByName_WhenNameUsesDifferentCasing_ReturnsHotelFromDatabase()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        FunctionTestSupport.SeedHotel(context);
        var function = new HotelsApi(FunctionTestSupport.CreateHotelService(context), NullLoggerFactory.Instance);
        var request = FunctionTestSupport.CreateRequest("GET", new Dictionary<string, string> { ["name"] = "gRaNd hOtEl" });

        var response = await function.GetHotelByName(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var hotels = Assert.IsType<HotelViewModel[]>(await FunctionTestSupport.ReadJsonAsync<HotelViewModel[]>(response));
        Assert.Equal("Grand Hotel", Assert.Single(hotels).Name);
    }

    [Fact]
    public async Task GetHotelByName_WhenNameIsMissing_ReturnsBadRequest()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var function = new HotelsApi(FunctionTestSupport.CreateHotelService(context), NullLoggerFactory.Instance);

        var response = await function.GetHotelByName(FunctionTestSupport.CreateRequest("GET"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Please provide a hotel name", await FunctionTestSupport.ReadBodyAsync(response));
    }

    [Fact]
    public async Task GetHotelByName_WhenNameIsTooShort_ReturnsBadRequest()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var function = new HotelsApi(FunctionTestSupport.CreateHotelService(context), NullLoggerFactory.Instance);
        var request = FunctionTestSupport.CreateRequest("GET", new Dictionary<string, string> { ["name"] = "ab" });

        var response = await function.GetHotelByName(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("at least 3 characters", await FunctionTestSupport.ReadBodyAsync(response));
    }

    [Fact]
    public async Task GetHotelByName_WhenHotelDoesNotExist_ReturnsEmptyArray()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var function = new HotelsApi(FunctionTestSupport.CreateHotelService(context), NullLoggerFactory.Instance);
        var request = FunctionTestSupport.CreateRequest("GET", new Dictionary<string, string> { ["name"] = "Missing Hotel" });

        var response = await function.GetHotelByName(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(Assert.IsType<HotelViewModel[]>(await FunctionTestSupport.ReadJsonAsync<HotelViewModel[]>(response)));
    }
}

[Collection("Sequential")]
public class ExistingBookingFunctionsIntegrationTests
{
    [Fact]
    public async Task GetExistingBooking_ReturnsBookingFromDatabase()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var hotel = FunctionTestSupport.SeedHotel(context);
        var startDate = DateTime.Today.AddDays(3);
        var endDate = startDate.AddDays(1);
        var customer = new Customer
        {
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane@example.com",
            Phone = "+1 (555) 123-4567",
            Address = "456 Oak St"
        };
        var booking = new Booking
        {
            Customer = customer,
            BookingReference = "BOOKING-123",
            TotalPrice = 300,
            RoomBookings = new List<RoomBooking>()
        };
        booking.RoomBookings.Add(new RoomBooking
        {
            Booking = booking,
            Room = hotel.Rooms[0],
            StartDate = startDate,
            EndDate = endDate,
            GuestBookings = new List<GuestBooking>()
        });
        context.Bookings.Add(booking);
        await context.SaveChangesAsync();

        var function = new ExistingBookingsFunction(
            NullLogger<ExistingBookingsFunction>.Instance,
            FunctionTestSupport.CreateBookingService(context));
        var request = FunctionTestSupport.CreateRequest(
            "GET",
            new Dictionary<string, string> { ["BookingReference"] = "BOOKING-123" });

        var response = await function.GetExistingBooking(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await FunctionTestSupport.ReadJsonAsync<BookingResponseViewModel>(response);
        Assert.NotNull(result);
        Assert.Equal("BOOKING-123", result.BookingReference);
        Assert.Equal("Jane Doe", result.CustomerName);
        Assert.Equal("Grand Hotel", Assert.Single(result.RoomBookings!).HotelName);
    }

    [Fact]
    public async Task GetExistingBooking_WhenBookingHasNoRoomBookings_ReturnsNotFound()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var booking = new Booking
        {
            Customer = new Customer
            {
                FirstName = "Jane",
                LastName = "Doe",
                Email = "jane@example.com",
                Phone = "+1 (555) 123-4567",
                Address = "456 Oak St"
            },
            BookingReference = "BOOKING-WITHOUT-ROOMS",
            TotalPrice = 0,
            RoomBookings = new List<RoomBooking>()
        };
        context.Bookings.Add(booking);
        await context.SaveChangesAsync();
        var function = new ExistingBookingsFunction(
            NullLogger<ExistingBookingsFunction>.Instance,
            FunctionTestSupport.CreateBookingService(context));
        var request = FunctionTestSupport.CreateRequest(
            "GET",
            new Dictionary<string, string> { ["BookingReference"] = booking.BookingReference });

        var response = await function.GetExistingBooking(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "Booking not found for reference: BOOKING-WITHOUT-ROOMS",
            await FunctionTestSupport.ReadBodyAsync(response));
        Assert.Empty(booking.RoomBookings);
    }

    [Fact]
    public async Task GetExistingBooking_WhenReferenceIsMissing_ReturnsBadRequest()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var function = new ExistingBookingsFunction(
            NullLogger<ExistingBookingsFunction>.Instance,
            FunctionTestSupport.CreateBookingService(context));

        var response = await function.GetExistingBooking(FunctionTestSupport.CreateRequest("GET"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Please provide a booking reference", await FunctionTestSupport.ReadBodyAsync(response));
    }

    [Fact]
    public async Task GetExistingBooking_WhenReferenceIsUnknown_ReturnsNotFound()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var function = new ExistingBookingsFunction(
            NullLogger<ExistingBookingsFunction>.Instance,
            FunctionTestSupport.CreateBookingService(context));
        var request = FunctionTestSupport.CreateRequest(
            "GET",
            new Dictionary<string, string> { ["BookingReference"] = "MISSING-BOOKING" });

        var response = await function.GetExistingBooking(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Booking not found for reference: MISSING-BOOKING", await FunctionTestSupport.ReadBodyAsync(response));
    }
}

[Collection("Sequential")]
public class BookingFunctionsIntegrationTests
{
    [Fact]
    public async Task GetAvailableHotelRooms_ReturnsHotelAndRoomFromDatabase()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        FunctionTestSupport.SeedHotel(context);
        var function = new AvailableHotelRooms(
            NullLogger<AvailableHotelRooms>.Instance,
            FunctionTestSupport.CreateHotelService(context));
        var request = FunctionTestSupport.CreateRequest("GET", new Dictionary<string, string>
        {
            ["startDate"] = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"),
            ["endDate"] = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd"),
            ["numberOfGuests"] = "2"
        });

        var response = await function.GetAvailableHotelRooms(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var hotels = await FunctionTestSupport.ReadJsonAsync<HotelViewModel[]>(response);
        Assert.NotNull(hotels);
        var hotel = Assert.Single(hotels);
        Assert.Equal("Grand Hotel", hotel.Name);
        Assert.Single(hotel.Rooms!);
    }

    [Fact]
    public async Task GetAvailableHotelRooms_WhenQueryIsMissing_ReturnsBadRequest()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var function = new AvailableHotelRooms(
            NullLogger<AvailableHotelRooms>.Instance,
            FunctionTestSupport.CreateHotelService(context));

        var response = await function.GetAvailableHotelRooms(FunctionTestSupport.CreateRequest("GET"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Please provide startDate, endDate, and numberOfGuests", await FunctionTestSupport.ReadBodyAsync(response));
    }

    [Theory]
    [InlineData("not-a-date", "2030-01-02", "2")]
    [InlineData("2030-01-01", "not-a-date", "2")]
    [InlineData("2030-01-01", "2030-01-02", "not-a-number")]
    public async Task GetAvailableHotelRooms_WhenQueryHasInvalidValues_ReturnsBadRequest(
        string startDate,
        string endDate,
        string numberOfGuests)
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var function = new AvailableHotelRooms(
            NullLogger<AvailableHotelRooms>.Instance,
            FunctionTestSupport.CreateHotelService(context));
        var request = FunctionTestSupport.CreateRequest("GET", new Dictionary<string, string>
        {
            ["startDate"] = startDate,
            ["endDate"] = endDate,
            ["numberOfGuests"] = numberOfGuests
        });

        var response = await function.GetAvailableHotelRooms(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Invalid date or number format.", await FunctionTestSupport.ReadBodyAsync(response));
    }

    [Fact]
    public async Task GetAvailableHotelRooms_WhenNoHotelCanFitGuests_ReturnsEmptyArray()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        FunctionTestSupport.SeedHotel(context);
        var function = new AvailableHotelRooms(
            NullLogger<AvailableHotelRooms>.Instance,
            FunctionTestSupport.CreateHotelService(context));
        var request = FunctionTestSupport.CreateRequest("GET", new Dictionary<string, string>
        {
            ["startDate"] = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd"),
            ["endDate"] = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd"),
            ["numberOfGuests"] = "99"
        });

        var response = await function.GetAvailableHotelRooms(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(Assert.IsType<HotelViewModel[]>(await FunctionTestSupport.ReadJsonAsync<HotelViewModel[]>(response)));
    }

    [Fact]
    public async Task Booking_CreatesBookingInDatabase()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        FunctionTestSupport.SeedHotel(context);
        var function = new BookRoom(
            NullLogger<BookRoom>.Instance,
            FunctionTestSupport.CreateBookingService(context),
            new BookingRequestViewModelValidator());
        var startDate = DateTime.Today.AddDays(2);
        var requestBody = JsonSerializer.Serialize(CreateValidBookingRequest(startDate));
        var request = FunctionTestSupport.CreateRequest("POST", body: requestBody);

        var response = await function.Booking(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await FunctionTestSupport.ReadJsonAsync<BookingResponseViewModel>(response);
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.BookingReference));
        Assert.Equal("Alice Smith", result.CustomerName);
        Assert.Single(result.RoomBookings!);
        Assert.Equal(300, result.TotalPrice);
        Assert.Single(context.Bookings);
        Assert.Single(context.RoomBookings);
    }

    [Fact]
    public async Task Booking_WhenRoomIsAlreadyBooked_ReturnsNotFoundWithoutCreatingBooking()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var hotel = FunctionTestSupport.SeedHotel(context);
        var startDate = DateTime.Today.AddDays(2);
        var existingBooking = new Booking
        {
            Customer = new Customer
            {
                FirstName = "Jane",
                LastName = "Doe",
                Email = "jane@example.com",
                Phone = "+1 (555) 123-4567",
                Address = "456 Oak St"
            },
            BookingReference = "EXISTING-BOOKING",
            TotalPrice = 300,
            RoomBookings = new List<RoomBooking>()
        };
        existingBooking.RoomBookings.Add(new RoomBooking
        {
            Booking = existingBooking,
            Room = hotel.Rooms[0],
            StartDate = startDate,
            EndDate = startDate.AddDays(1),
            GuestBookings = new List<GuestBooking>()
        });
        context.Bookings.Add(existingBooking);
        await context.SaveChangesAsync();
        var function = new BookRoom(
            NullLogger<BookRoom>.Instance,
            FunctionTestSupport.CreateBookingService(context),
            new BookingRequestViewModelValidator());
        var requestBody = JsonSerializer.Serialize(CreateValidBookingRequest(startDate));

        var response = await function.Booking(FunctionTestSupport.CreateRequest("POST", body: requestBody));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(
            "Room not available: Hotel 'Grand Hotel', Room Number '101'",
            await FunctionTestSupport.ReadBodyAsync(response));
        Assert.Single(context.Bookings);
        Assert.Single(context.RoomBookings);
    }

    [Fact]
    public async Task Booking_WhenRequestBodyIsNull_ReturnsBadRequest()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var function = new BookRoom(
            NullLogger<BookRoom>.Instance,
            FunctionTestSupport.CreateBookingService(context),
            new BookingRequestViewModelValidator());

        var response = await function.Booking(FunctionTestSupport.CreateRequest("POST", body: "null"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("There was no Booking Request supplied", await FunctionTestSupport.ReadBodyAsync(response));
    }

    [Fact]
    public async Task Booking_WhenRequestIsInvalid_ReturnsBadRequest()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var function = new BookRoom(
            NullLogger<BookRoom>.Instance,
            FunctionTestSupport.CreateBookingService(context),
            new BookingRequestViewModelValidator());
        var invalidRequest = CreateValidBookingRequest(DateTime.Today.AddDays(2));
        invalidRequest.Customer.Phone = string.Empty;
        var requestBody = JsonSerializer.Serialize(invalidRequest);

        var response = await function.Booking(FunctionTestSupport.CreateRequest("POST", body: requestBody));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("The Booking Request supplied to the booking service contained errors.", await FunctionTestSupport.ReadBodyAsync(response));
    }

    [Fact]
    public async Task Booking_WhenHotelDoesNotExist_ReturnsNotFound()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        var function = new BookRoom(
            NullLogger<BookRoom>.Instance,
            FunctionTestSupport.CreateBookingService(context),
            new BookingRequestViewModelValidator());
        var requestBody = JsonSerializer.Serialize(CreateValidBookingRequest(DateTime.Today.AddDays(2), "Unknown Hotel"));

        var response = await function.Booking(FunctionTestSupport.CreateRequest("POST", body: requestBody));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Hotel not found: Unknown Hotel", await FunctionTestSupport.ReadBodyAsync(response));
        Assert.Empty(context.Bookings);
    }

    [Fact]
    public async Task Booking_WhenRoomDoesNotExist_ReturnsNotFound()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        FunctionTestSupport.SeedHotel(context);
        var function = new BookRoom(
            NullLogger<BookRoom>.Instance,
            FunctionTestSupport.CreateBookingService(context),
            new BookingRequestViewModelValidator());
        var request = CreateValidBookingRequest(DateTime.Today.AddDays(2));
        request.Rooms[0].RoomNumber = 999;
        var requestBody = JsonSerializer.Serialize(request);

        var response = await function.Booking(FunctionTestSupport.CreateRequest("POST", body: requestBody));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Room not found", await FunctionTestSupport.ReadBodyAsync(response));
        Assert.Empty(context.Bookings);
    }

    private static BookingRequestViewModel CreateValidBookingRequest(DateTime startDate, string hotelName = "Grand Hotel") =>
        new()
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
                Name = hotelName,
                Address = "123 Main St",
                Phone = "+1 555 111 2222"
            },
            Rooms = new List<RoomBookingViewModel>
            {
                new()
                {
                    HotelName = hotelName,
                    RoomType = "Double",
                    RoomNumber = 101,
                    PricePerNight = 150,
                    Capacity = 2,
                    Guests = new List<CustomerViewModel>
                    {
                        new()
                        {
                            FirstName = "Alice",
                            LastName = "Smith",
                            Email = "alice@example.com",
                            Phone = "+1 (555) 123-4567",
                            Address = "123 Main St"
                        }
                    }
                }
            },
            StartDate = startDate,
            EndDate = startDate.AddDays(1)
        };
}
