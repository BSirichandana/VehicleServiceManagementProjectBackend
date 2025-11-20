using System.ComponentModel.DataAnnotations;

namespace VehicleService.Models
{
    //this store the update,delete add actions of admin and user in seperate table
    public class AuditLog
    {
        
        public int Id { get; set; }

        [Required, StringLength(20)]
        public string Action { get; set; } // e.g., Add, Update, SoftDelete

        [Required, StringLength(100)]
        public string PerformedBy { get; set; } // Admin email or UserId

        [Required]
        public DateTime Timestamp { get; set; }

        [Required]
        public string Details { get; set; } // JSON of old/new values
    

}
}
