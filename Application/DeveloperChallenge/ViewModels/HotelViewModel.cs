namespace DeveloperChallenge.ViewModels
{
    public class HotelViewModel
    {
        public required string Name { get; set; }
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public List<RoomViewModel> Rooms { get; set; } = new();
    }
}
