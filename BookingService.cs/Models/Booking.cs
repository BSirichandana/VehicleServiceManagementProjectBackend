using System;
using System.ComponentModel.DataAnnotations;

namespace BookingService.cs.Models
{
    public class Booking
    {
        [Key]
        public int BookingId { get; set; }

        [Required(ErrorMessage = "UserId is required")]
        public int UserId { get; set; }

        [Required(ErrorMessage = "VehicleId is required")]
        public int VehicleId { get; set; }

        [Required(ErrorMessage = "ServiceCenterId is required")]
        public int ServiceCenterId { get; set; }

      


        [Required(ErrorMessage = "ServiceTypeId is required")]
        public int ServiceTypeId { get; set; } // ✅ New field


        [Required(ErrorMessage = "Date is required")]
        public DateTime Date { get; set; }

        [Required(ErrorMessage = "TimeSlot is required")]
        [StringLength(50, ErrorMessage = "TimeSlot cannot exceed 50 characters")]
        public string TimeSlot { get; set; }

      
        [StringLength(20, ErrorMessage = "Status cannot exceed 20 characters")]
        public string Status { get; set; }

    }
}