using DeveloperChallenge.Validators;
using System.ComponentModel.DataAnnotations;

namespace DeveloperChallenge.ViewModels
{
    public class BookingRequestViewModel
    {
        [Required]
        public required CustomerViewModel Customer { get; set; }
        [Required]
        public required HotelBookingViewModel Hotel { get; set; }
        [Required]
        public required List<RoomBookingViewModel> Rooms { get; set; }
        [Required]
        [DataType(DataType.Date)]
        [FutureDate()]
        public required DateTime StartDate { get; set; }
        [Required]
        [DataType(DataType.Date)]
        [DateGreater("StartDate")]
        public required DateTime EndDate { get; set; }
    }
}
