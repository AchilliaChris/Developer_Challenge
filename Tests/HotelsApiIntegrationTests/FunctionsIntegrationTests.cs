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
    public async Task Booking_CreatesBookingInDatabase()
    {
        using var context = FunctionTestSupport.CreateDbContext();
        FunctionTestSupport.SeedHotel(context);
        var function = new BookRoom(
            NullLogger<BookRoom>.Instance,
            FunctionTestSupport.CreateBookingService(context),
            new BookingRequestViewModelValidator());
        var startDate = DateTime.Today.AddDays(2);
        var requestBody = JsonSerializer.Serialize(new BookingRequestViewModel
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
        });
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
}
