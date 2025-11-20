

using BookingService.cs.Data;
using BookingService.cs.DTOs;
using BookingService.cs.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;

namespace BookingService.cs.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BookingController : ControllerBase
    {
        private readonly BookingDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public BookingController(BookingDbContext context, IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirst("UserId")?.Value;
            return int.TryParse(userIdClaim, out var userId) ? userId : 0;
        }

        private string GetUserRole() => User.FindFirstValue(ClaimTypes.Role);

        [HttpPost]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> CreateBooking([FromBody] Booking booking)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            booking.UserId = GetUserId();
            booking.Status = "Pending";

            await _context.Bookings.AddAsync(booking);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetBookingById), new { id = booking.BookingId }, booking);
        }

        // ✅ Get Booking by ID
        [HttpGet("{id}")]
        [Authorize]
        public async Task<IActionResult> GetBookingById(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            if (GetUserRole() == "User" && booking.UserId != GetUserId())
                return Forbid();

            return Ok(booking);
        }

        // ✅ Get All Bookings (Admin)
        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllBookings()
        {
            var bookings = await _context.Bookings.ToListAsync();
            var client = _httpClientFactory.CreateClient();
            var token = Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Split(" ").Last());

            var userServiceUrl = _configuration["ServiceUrls:UserService"];
            var vehicleServiceUrl = _configuration["ServiceUrls:VehicleService"];
            var serviceCenterUrl = _configuration["ServiceUrls:ServiceCenterService"];

            var enrichedBookings = new List<object>();

            foreach (var booking in bookings)
            {
                var user = await GetExternalData<UserDto>(client, $"{userServiceUrl}/{booking.UserId}");
                var vehicle = await GetExternalData<VehicleDto>(client, $"{vehicleServiceUrl}/{booking.VehicleId}");
                var serviceCenter = await GetExternalData<ServiceCenterDto>(client, $"{serviceCenterUrl}/center/{booking.ServiceCenterId}");
                var selectedServiceType = await GetExternalData<ServiceTypeDto>(client, $"{serviceCenterUrl}/service-type/{booking.ServiceTypeId}");

                enrichedBookings.Add(new
                {
                    booking.BookingId,
                    UserName = user?.Name,
                    VehicleModel = vehicle?.Model,
                    ServiceCenterName = serviceCenter?.Name,
                    Date = booking.Date,
                    TimeSlot = booking.TimeSlot,
                    Status = booking.Status,
                    ServiceTypeId = booking.ServiceTypeId,
                    ServiceTypeName = selectedServiceType?.Description,
                    EstimatedCost = selectedServiceType?.Price ?? 0
                });
            }

            return Ok(enrichedBookings);
        }

        // ✅ Get User Bookings
        [HttpGet("user")]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> GetUserBookings()
        {
            int userId = GetUserId();
            var bookings = await _context.Bookings.Where(b => b.UserId == userId).ToListAsync();
            return Ok(bookings);
        }

      
        [HttpPut("{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateBookingStatus(int id, [FromBody] string status)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            // ✅ Prevent update if booking is already canceled
            if (booking.Status == "Canceled")
                return BadRequest("Cannot update status because the booking is already canceled.");

            if (status != "Accepted" && status != "Rejected")
                return BadRequest("Invalid status. Only 'Accepted' or 'Rejected' allowed.");

            booking.Status = status;
            await _context.SaveChangesAsync();
            return Ok(booking);
        }
        [HttpPut("{id}")]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> UpdateBooking(int id, [FromBody] Booking updatedBooking)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
                return NotFound();

            // Ensure the user owns the booking
            if (booking.UserId != GetUserId())
                return Forbid();

            // Update allowed fields
            booking.Date = updatedBooking.Date;
            booking.TimeSlot = updatedBooking.TimeSlot;
            booking.ServiceCenterId = updatedBooking.ServiceCenterId;
            booking.ServiceTypeId = updatedBooking.ServiceTypeId;

            // Reset status to Pending after update
            booking.Status = "Pending";

            await _context.SaveChangesAsync();
            return Ok(booking);
        }

        // ✅ Cancel Booking (User)
        [HttpDelete("{id}")]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> CancelBooking(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            if (booking.UserId != GetUserId()) return Forbid();

            booking.Status = "Canceled";
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ✅ Get Booking Details with External Data
        [HttpGet("details/{id}")]
        [Authorize]
        public async Task<IActionResult> GetBookingDetails(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            if (GetUserRole() == "User" && booking.UserId != GetUserId())
                return Forbid();

            var client = _httpClientFactory.CreateClient();
            var token = Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Split(" ").Last());

            var userServiceUrl = _configuration["ServiceUrls:UserService"];
            var vehicleServiceUrl = _configuration["ServiceUrls:VehicleService"];
            var serviceCenterUrl = _configuration["ServiceUrls:ServiceCenterService"];

            var user = await GetExternalData<UserDto>(client, $"{userServiceUrl}/{booking.UserId}");
            var vehicle = await GetExternalData<VehicleDto>(client, $"{vehicleServiceUrl}/{booking.VehicleId}");
            var serviceCenter = await GetExternalData<ServiceCenterDto>(client, $"{serviceCenterUrl}/center/{booking.ServiceCenterId}");
           
// ✅ Fetch service type details from ServiceType API
//var serviceTypeUrl = _configuration["ServiceUrls:ServiceTypeService"]; // Add this in appsettings.json
var selectedServiceType = await GetExternalData<ServiceTypeDto>(client, $"{serviceCenterUrl}/service-type/{booking.ServiceTypeId}");

            var dto = new
            {
                booking.BookingId,
                UserName = user?.Name,
                VehicleModel = vehicle?.Model,
                ServiceCenterName = serviceCenter?.Name,
                Date = booking.Date,
                TimeSlot = booking.TimeSlot,
                Status = booking.Status,
                ServiceTypeId = booking.ServiceTypeId,
                ServiceTypeName = selectedServiceType?.Description,
                EstimatedCost = selectedServiceType?.Price ?? 0
            };

            return Ok(dto);
        }

        private async Task<T?> GetExternalData<T>(HttpClient client, string url)
        {
            var response = await client.GetAsync(url);
            if (!response.IsSuccessStatusCode) return default;
            var content = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
    }
}



















































