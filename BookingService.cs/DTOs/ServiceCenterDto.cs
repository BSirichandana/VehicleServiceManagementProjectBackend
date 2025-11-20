namespace BookingService.cs.DTOs
{

    public class ServiceCenterDto
    {
        public int ServiceCenterId { get; set; }
        public string Name { get; set; }
        public string Location { get; set; }
        public List<ServiceTypeDto> ServiceTypes { get; set; } // ✅ Updated
    }

}
