using System.ComponentModel.DataAnnotations;

namespace BookingService.cs.DTOs
{
    public class BookingDetailsDto
    {
            public int BookingId { get; set; }
            public string UserName { get; set; }
            public string VehicleModel { get; set; }
            public string ServiceCenterName { get; set; }
            public DateTime Date { get; set; }
            public string TimeSlot { get; set; }
            public string Status { get; set; }
        public int ServiceTypeId { get; set; } // ✅ New field

        public List<string> ServiceTypes { get; set; } // ✅ New fiel

    }
}
