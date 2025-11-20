using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using VehicleService.Data;
using VehicleService.Models;

namespace VehicleService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VehicleController : ControllerBase
    {
        private readonly VehicleDbContext _context;

        public VehicleController(VehicleDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> AddVehicle([FromBody] Vehicle vehicle)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            await _context.Vehicles.AddAsync(vehicle);
            await _context.SaveChangesAsync();

            await LogAction("Add", vehicle.VehicleId, JsonSerializer.Serialize(vehicle));

            return CreatedAtAction(nameof(GetVehicleById), new { id = vehicle.VehicleId }, vehicle);
        }

       
        [HttpGet("{id}")]
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> GetVehicleById(int id)
        {
            var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.VehicleId == id && !v.IsDeleted);
            if (vehicle == null) return NotFound();

            var loggedInUserId = User.FindFirst("UserId")?.Value;
            if (!User.IsInRole("Admin") && loggedInUserId != vehicle.UserId.ToString())
                return Forbid();

            return Ok(vehicle);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllVehicles(int page = 1, int pageSize = 10)
        {
            var vehicles = await _context.Vehicles
                .Where(v => !v.IsDeleted)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(vehicles);
        }

        [HttpGet("user/{userId}")]
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> GetVehiclesByUser(int userId)
        {
            var loggedInUserId = User.FindFirst("UserId")?.Value;
            if (!User.IsInRole("Admin") && loggedInUserId != userId.ToString())
                return Forbid();

            var vehicles = await _context.Vehicles.Where(v => v.UserId == userId && !v.IsDeleted).ToListAsync();
            return Ok(vehicles);
        }

        // ✅ Update Vehicle
        [HttpPut("{id}")]
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> UpdateVehicle(int id, [FromBody] Vehicle updatedVehicle)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var vehicle = await _context.Vehicles.FindAsync(id);
            if (vehicle == null || vehicle.IsDeleted) return NotFound();

            var loggedInUserId = User.FindFirst("UserId")?.Value;
            if (!User.IsInRole("Admin") && loggedInUserId != vehicle.UserId.ToString())
                return Forbid();

            var oldData = JsonSerializer.Serialize(vehicle);

            vehicle.Make = updatedVehicle.Make;
            vehicle.Model = updatedVehicle.Model;
            vehicle.Year = updatedVehicle.Year;
            vehicle.RegistrationNumber = updatedVehicle.RegistrationNumber;

            await _context.SaveChangesAsync();

            await LogAction("Update", id, $"Old: {oldData}, New: {JsonSerializer.Serialize(updatedVehicle)}");

            return NoContent();
        }

        
        [HttpDelete("{id}")]
        [Authorize(Roles = "User,Admin")] // ✅ Allow both
        public async Task<IActionResult> DeleteVehicle(int id)
        {
            var vehicle = await _context.Vehicles.FindAsync(id);
            if (vehicle == null || vehicle.IsDeleted) return NotFound();

            var loggedInUserId = User.FindFirst("UserId")?.Value;
            if (!User.IsInRole("Admin") && loggedInUserId != vehicle.UserId.ToString())
                return Forbid(); // ✅ Prevent deleting others' vehicles

            vehicle.IsDeleted = true; // ✅ Soft delete
            await _context.SaveChangesAsync();

            await LogAction("SoftDelete", id, JsonSerializer.Serialize(vehicle));

            return NoContent();
        }
       

        private async Task LogAction(string action, int vehicleId, string details)
        {
            var userName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ?? "Unknown";
            var userRole = User.FindFirst("role")?.Value
               ?? User.FindFirst(ClaimTypes.Role)?.Value
               ?? "Unknown";
            

            var auditLog = new AuditLog
            {
                Action = action,
                PerformedBy = $"{userName} ({userRole})", 
                Timestamp = DateTime.UtcNow,
                Details = $"VehicleId: {vehicleId}, {details}"
            };

            await _context.AuditLogs.AddAsync(auditLog);
            await _context.SaveChangesAsync();
        }
    }
}