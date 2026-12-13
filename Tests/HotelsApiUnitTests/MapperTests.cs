using DataAccess;
using DeveloperChallenge.Mappers;
using DeveloperChallenge.ViewModels;

namespace HotelsApiUnitTests;

public class MapperTests
{
    [Fact]
    public void MapHotelToHotelViewModel_MapsHotelAndRoomProperties()
    {
        var hotel = new Hotel
        {
            Name = "Grand Hotel",
            Address = "123 Main St",
            Phone = "555-0100",
            Rooms = new List<Room>()
        };
        hotel.Rooms.Add(new Room
        {
            Hotel = hotel,
            RoomTypeId = (int)RoomType.Double,
            RoomNumber = 12,
            PricePerNight = 175,
            Capacity = 2
        });

        var result = Mapper.MapHotelToHotelViewModel(hotel);

        Assert.Equal("Grand Hotel", result.Name);
        Assert.Equal("123 Main St", result.Address);
        Assert.Equal("555-0100", result.Phone);
        var room = Assert.Single(result.Rooms);
        Assert.Equal("Grand Hotel", room.HotelName);
        Assert.Equal(nameof(RoomType.Double), room.RoomType);
        Assert.Equal(12, room.RoomNumber);
        Assert.Equal(175, room.PricePerNight);
        Assert.Equal(2, room.Capacity);
    }

    [Fact]
    public void MapHotelToHotelViewModel_WhenRoomsAreNull_ReturnsEmptyRoomList()
    {
        var hotel = new Hotel
        {
            Name = "Roomless Hotel",
            Address = "Address",
            Phone = "555-0101",
            Rooms = null!
        };

        var result = Mapper.MapHotelToHotelViewModel(hotel);

        Assert.Empty(result.Rooms);
    }

    [Fact]
    public void MapRoomToRoomViewModel_WhenHotelIsMissing_UsesEmptyHotelName()
    {
        var room = new Room
        {
            Hotel = null!,
            RoomTypeId = 99,
            RoomNumber = 7,
            PricePerNight = 80,
            Capacity = 1
        };

        var result = Mapper.MapRoomToRoomViewModel(room);

        Assert.Equal(string.Empty, result.HotelName);
        Assert.Equal("99", result.RoomType);
        Assert.Equal(7, result.RoomNumber);
        Assert.Equal(80, result.PricePerNight);
        Assert.Equal(1, result.Capacity);
    }
}
