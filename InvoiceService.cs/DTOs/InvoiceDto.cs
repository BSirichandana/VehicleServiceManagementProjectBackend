namespace InvoiceService.cs.DTOs
{
    public class InvoiceDto
    {
        
            public int InvoiceId { get; set; }
            public int BookingId { get; set; }

            // User Info
            public string UserName { get; set; }
            public string Email { get; set; }

            // Vehicle Info
            public string VehicleName { get; set; }
            public string VehicleNumber { get; set; }

            // Service Info
            public string ServiceCenterName { get; set; }
            public string ServiceType { get; set; }

            // Booking Info
            public DateTime Date { get; set; }
            public string TimeSlot { get; set; }

            // Invoice Info
            public decimal TotalAmount { get; set; }
            public string PaymentStatus { get; set; }
            public DateTime CreatedDate { get; set; }
        
    }
}
