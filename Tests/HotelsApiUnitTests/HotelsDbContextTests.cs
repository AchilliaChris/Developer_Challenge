using DataAccess;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace HotelsApiUnitTests;

public class HotelsDbContextTests
{
    [Fact]
    public async Task SaveChanges_RoundTripsHotelBookingGraphAndPayment()
    {
        var options = new DbContextOptionsBuilder<HotelsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new HotelsDbContext(options);

        var hotel = new Hotel { Name = "Harbor Hotel", Address = "1 Pier Road", Phone = "555-0101", Rooms = new List<Room>() };
        var customer = new Customer
        {
            FirstName = "Riley",
            LastName = "Morgan",
            Address = "2 Bay Street",
            Email = "riley@example.test",
            Phone = "555-0102"
        };
        context.AddRange(hotel, customer);
        await context.SaveChangesAsync();

        var room = new Room
        {
            Hotel_Id = hotel.HotelId,
            Hotel = hotel,
            RoomTypeId = 3,
            RoomNumber = 42,
            PricePerNight = 175.5,
            Capacity = 2,
            RoomBookings = new List<RoomBooking>()
        };
        context.Rooms.Add(room);
        await context.SaveChangesAsync();

        var booking = new Booking
        {
            Customer_Id = customer.CustomerId,
            Customer = customer,
            BookingReference = "ROUNDTRIP-REF",
            TotalPrice = 351.0,
            Cancelled = true,
            RoomBookings = new List<RoomBooking>()
        };
        context.Bookings.Add(booking);
        await context.SaveChangesAsync();

        var startDate = new DateTime(2026, 12, 20);
        var endDate = new DateTime(2026, 12, 21);
        var roomBooking = new RoomBooking
        {
            Booking_Id = booking.BookingId,
            Booking = booking,
            Room_Id = room.RoomId,
            Room = room,
            StartDate = startDate,
            EndDate = endDate,
            GuestBookings = new List<GuestBooking>()
        };
        context.RoomBookings.Add(roomBooking);
        await context.SaveChangesAsync();

        var guestBooking = new GuestBooking
        {
            RoomBooking_Id = roomBooking.RoomBookingId,
            RoomBooking = roomBooking,
            GuestId = customer.CustomerId,
            Guest = customer
        };
        var paymentDate = new DateTime(2026, 12, 1);
        var payment = new Payment
        {
            Booking_Id = booking.BookingId,
            PaymentDate = paymentDate,
            Amount = 351.0,
            PaymentMethod = "Card"
        };
        context.AddRange(guestBooking, payment);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var savedBooking = await context.Bookings
            .Include(item => item.Customer)
            .Include(item => item.RoomBookings)
                .ThenInclude(item => item.Room)
                    .ThenInclude(item => item.Hotel)
            .Include(item => item.RoomBookings)
                .ThenInclude(item => item.GuestBookings)
                    .ThenInclude(item => item.Guest)
            .SingleAsync(item => item.BookingReference == "ROUNDTRIP-REF");
        var savedPayment = await context.Payments.SingleAsync();

        Assert.Equal(customer.CustomerId, savedBooking.Customer_Id);
        Assert.Equal("Riley", savedBooking.Customer.FirstName);
        Assert.Equal("Morgan", savedBooking.Customer.LastName);
        Assert.Equal("2 Bay Street", savedBooking.Customer.Address);
        Assert.Equal("riley@example.test", savedBooking.Customer.Email);
        Assert.Equal("555-0102", savedBooking.Customer.Phone);
        Assert.Equal(351.0, savedBooking.TotalPrice);
        Assert.True(savedBooking.Cancelled);

        var savedRoomBooking = Assert.Single(savedBooking.RoomBookings);
        Assert.Equal(startDate, savedRoomBooking.StartDate);
        Assert.Equal(endDate, savedRoomBooking.EndDate);
        Assert.Equal(room.RoomId, savedRoomBooking.Room_Id);
        Assert.Equal(42, savedRoomBooking.Room.RoomNumber);
        Assert.Equal(3, savedRoomBooking.Room.RoomTypeId);
        Assert.Equal(175.5, savedRoomBooking.Room.PricePerNight);
        Assert.Equal(2, savedRoomBooking.Room.Capacity);
        Assert.Equal("Harbor Hotel", savedRoomBooking.Room.Hotel.Name);
        Assert.Equal("1 Pier Road", savedRoomBooking.Room.Hotel.Address);
        Assert.Equal("555-0101", savedRoomBooking.Room.Hotel.Phone);

        var savedGuestBooking = Assert.Single(savedRoomBooking.GuestBookings);
        Assert.Equal(customer.CustomerId, savedGuestBooking.GuestId);
        Assert.Equal("riley@example.test", savedGuestBooking.Guest.Email);
        Assert.Equal(booking.BookingId, savedPayment.Booking_Id);
        Assert.Equal(paymentDate, savedPayment.PaymentDate);
        Assert.Equal(351.0, savedPayment.Amount);
        Assert.Equal("Card", savedPayment.PaymentMethod);
    }

    [Fact]
    public void Model_UsesConfiguredForeignKeysAndDeleteBehavior()
    {
        var options = new DbContextOptionsBuilder<HotelsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var context = new HotelsDbContext(options);

        AssertRelationship<Room, Hotel>(context, nameof(Room.Hotel_Id), DeleteBehavior.Cascade);
        AssertRelationship<RoomBooking, Room>(context, nameof(RoomBooking.Room_Id), DeleteBehavior.Cascade);
        AssertRelationship<RoomBooking, Booking>(context, nameof(RoomBooking.Booking_Id), DeleteBehavior.Cascade);
        AssertRelationship<GuestBooking, RoomBooking>(context, nameof(GuestBooking.RoomBooking_Id), DeleteBehavior.Cascade);
        AssertRelationship<Booking, Customer>(context, nameof(Booking.Customer_Id), DeleteBehavior.Cascade);
        AssertRelationship<GuestBooking, Customer>(context, nameof(GuestBooking.GuestId), DeleteBehavior.ClientNoAction);
    }

    [Fact]
    public void InitialMigration_OperationsAndModelsDescribeThePersistedSchema()
    {
        var options = new DbContextOptionsBuilder<HotelsDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=HotelsDbContextModelTests;Trusted_Connection=True;")
            .Options;
        using var context = new HotelsDbContext(options);
        var migrationsAssembly = context.GetService<IMigrationsAssembly>();
        var migrationId = Assert.Single(migrationsAssembly.Migrations.Keys);
        var migrationType = migrationsAssembly.Migrations[migrationId].GetTypeInfo();
        var migration = migrationsAssembly.CreateMigration(migrationType, context.Database.ProviderName!);
        var expectedTables = new[]
        {
            "Bookings", "Customers", "GuestBookings", "Hotels", "Payments", "RoomBookings", "Rooms"
        };

        var createdTables = migration.UpOperations
            .OfType<CreateTableOperation>()
            .Select(operation => operation.Name)
            .OrderBy(name => name)
            .ToArray();
        var droppedTables = migration.DownOperations
            .OfType<DropTableOperation>()
            .Select(operation => operation.Name)
            .OrderBy(name => name)
            .ToArray();

        Assert.Equal(expectedTables.OrderBy(name => name), createdTables);
        Assert.Equal(expectedTables.OrderBy(name => name), droppedTables);
        Assert.Equal(expectedTables.OrderBy(name => name), GetTableNames(migration.TargetModel));

        var snapshot = Assert.IsType<ModelSnapshot>(migrationsAssembly.ModelSnapshot, exactMatch: false);
        Assert.Equal(expectedTables.OrderBy(name => name), GetTableNames(snapshot.Model));
    }

    private static void AssertRelationship<TDependent, TPrincipal>(
        HotelsDbContext context,
        string foreignKeyProperty,
        DeleteBehavior deleteBehavior)
        where TDependent : class
        where TPrincipal : class
    {
        var entityType = context.Model.FindEntityType(typeof(TDependent));
        Assert.NotNull(entityType);

        var foreignKey = Assert.Single(
            entityType!.GetForeignKeys(),
            candidate => candidate.Properties.Any(property => property.Name == foreignKeyProperty));

        Assert.Equal(typeof(TPrincipal), foreignKey.PrincipalEntityType.ClrType);
        Assert.Equal(deleteBehavior, foreignKey.DeleteBehavior);
    }

    private static string[] GetTableNames(IModel model) => model.GetEntityTypes()
        .Select(entityType => entityType.GetTableName())
        .Where(tableName => tableName is not null)
        .OrderBy(tableName => tableName)
        .ToArray()!;
}
