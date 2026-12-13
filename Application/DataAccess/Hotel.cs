namespace DataAccess
{
    public class Hotel
    {
        public int HotelId { get; set; }
        public required string Name { get; set; }
        public required string Address { get; set; }
        public required string Phone { get; set; }
        public required List<Room> Rooms { get; set; }
    }
}
