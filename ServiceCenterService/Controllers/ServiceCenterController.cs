
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceCenterService.Data;
using ServiceCenterService.Models;

namespace ServiceCenterService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ServiceCenterController : ControllerBase
    {
        private readonly ServiceCenterDbContext _context;

        public ServiceCenterController(ServiceCenterDbContext context)
        {
            _context = context;
        }

        // ✅ Service Center Endpoints
        [HttpPost("add-center")]
        [Authorize(Roles = "Admin")]
        public IActionResult AddServiceCenter([FromBody] ServiceCenter center)
        {

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            bool exists = _context.ServiceCenters
                .Any(c => c.Name.ToLower() == center.Name.ToLower() && c.Location.ToLower() == center.Location.ToLower());

            if (exists)
                return Conflict(new { message = "Service center with this name and location already exists." });

            _context.ServiceCenters.Add(center);
            _context.SaveChanges();
            return CreatedAtAction(nameof(GetServiceCenterById), new { id = center.ServiceCenterId }, center);
        }
        

        [HttpGet("center/{id}")]
        [AllowAnonymous]
        public IActionResult GetServiceCenterById(int id)
        {
            var center = _context.ServiceCenters.Find(id);
            if (center == null) return NotFound();
            return Ok(center);
        }

       
        [HttpPut("update-center/{id}")]
        [Authorize(Roles = "Admin")]
        public IActionResult UpdateServiceCenter(int id, [FromBody] ServiceCenter updatedCenter)
        {

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var center = _context.ServiceCenters.Find(id);
            if (center == null) return NotFound();

            center.Name = updatedCenter.Name;
            center.Location = updatedCenter.Location;
            center.Contact = updatedCenter.Contact;

            _context.SaveChanges();
            return Ok(center);
        }
        [HttpDelete("delete-center/{id}")]
        [Authorize(Roles = "Admin")]
        public IActionResult SoftDeleteServiceCenter(int id)
        {
            var center = _context.ServiceCenters.Find(id);
            if (center == null || center.IsDeleted) return NotFound();

            center.IsDeleted = true;
            _context.SaveChanges();
            return NoContent();
        }
        // ✅ Mechanic Endpoints
        [HttpPost("add-mechanic")]
        [Authorize(Roles = "Admin")]
        public IActionResult AddMechanic([FromBody] Mechanic mechanic)
        {

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            bool exists = _context.Mechanics
                .Any(m => m.Name.ToLower() == mechanic.Name.ToLower() && m.ServiceCenterId == mechanic.ServiceCenterId);

            if (exists)
                return Conflict(new { message = "Mechanic with this name already exists in the service center." });

            _context.Mechanics.Add(mechanic);
            _context.SaveChanges();
            return CreatedAtAction(nameof(GetMechanicById), new { id = mechanic.MechanicId }, mechanic);
        }

        [HttpGet("mechanic/{id}")]
        [AllowAnonymous]
        public IActionResult GetMechanicById(int id)
        {
            var mechanic = _context.Mechanics.Find(id);
            if (mechanic == null) return NotFound();
            return Ok(mechanic);
        }

       
        [HttpPut("update-mechanic/{id}")]
        [Authorize(Roles = "Admin")]
        public IActionResult UpdateMechanic(int id, [FromBody] Mechanic updatedMechanic)
        {

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var mechanic = _context.Mechanics.Find(id);
            if (mechanic == null) return NotFound();

            mechanic.Name = updatedMechanic.Name;
            mechanic.Expertise = updatedMechanic.Expertise;

            _context.SaveChanges();
            return Ok(mechanic);
        }
        [HttpDelete("delete-mechanic/{id}")]
        [Authorize(Roles = "Admin")]
        public IActionResult SoftDeleteMechanic(int id)
        {
            var mechanic = _context.Mechanics.Find(id);
            if (mechanic == null || mechanic.IsDeleted) return NotFound();

            mechanic.IsDeleted = true;
            _context.SaveChanges();
            return NoContent();
        }
        // ✅ Service Type Endpoints
        [HttpPost("add-service-type")]
        [Authorize(Roles = "Admin")]
        public IActionResult AddServiceType([FromBody] ServiceType serviceType)
        {

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            bool exists = _context.ServiceTypes
                .Any(st => st.Description.ToLower() == serviceType.Description.ToLower());

            if (exists)
                return Conflict(new { message = "Service type with this description already exists." });

            _context.ServiceTypes.Add(serviceType);
            _context.SaveChanges();
            return CreatedAtAction(nameof(GetServiceTypeById), new { id = serviceType.ServiceTypeId }, serviceType);
        }

        [HttpGet("service-type/{id}")]
        [AllowAnonymous]
        public IActionResult GetServiceTypeById(int id)
        {
            var serviceType = _context.ServiceTypes.Find(id);
            if (serviceType == null) return NotFound();
            return Ok(serviceType);
        }

       
        [HttpPut("update-service-type/{id}")]
        [Authorize(Roles = "Admin")]
        public IActionResult UpdateServiceType(int id, [FromBody] ServiceType updatedType)
        {

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var serviceType = _context.ServiceTypes.Find(id);
            if (serviceType == null) return NotFound();

            serviceType.Description = updatedType.Description;
            serviceType.Price = updatedType.Price;

            _context.SaveChanges();
            return Ok(serviceType);
        }
        [HttpDelete("delete-service-type/{id}")]
        [Authorize(Roles = "Admin")]
        public IActionResult SoftDeleteServiceType(int id)
        {
            var serviceType = _context.ServiceTypes.Find(id);
            if (serviceType == null || serviceType.IsDeleted) return NotFound();

            serviceType.IsDeleted = true;
            _context.SaveChanges();
            return NoContent();
        }
      

        [HttpPost("assign-service-type")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult AssignServiceTypeToMechanic([FromBody] MechanicServiceType assignment)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            bool exists = _context.MechanicServiceTypes
                .Any(mst => mst.MechanicId == assignment.MechanicId && mst.ServiceTypeId == assignment.ServiceTypeId);

            if (exists)
                return Conflict(new { message = "This mechanic is already assigned to this service type." });

            try
            {
                _context.MechanicServiceTypes.Add(assignment);
                _context.SaveChanges();

                // ✅ Eager load related entities
                var result = _context.MechanicServiceTypes
                    .Include(mst => mst.Mechanic)
                    .Include(mst => mst.ServiceType)
                    .FirstOrDefault(mst => mst.Id == assignment.Id);

                // ✅ Return a clean DTO-like response
                return Ok(new
                {
                    result.Id,
                    result.MechanicId,
                    MechanicName = result.Mechanic?.Name,
                    result.ServiceTypeId,
                    ServiceTypeDescription = result.ServiceType?.Description
                });
            }
            catch (DbUpdateException ex)
            {
                return StatusCode(500, new { message = "Error assigning service type.", details = ex.InnerException?.Message });
            }
        }
        [HttpGet("centers")]
        [AllowAnonymous]
        public IActionResult GetAllServiceCenters()
        {
            return Ok(_context.ServiceCenters.Where(c => !c.IsDeleted).ToList());
        }

        [HttpGet("mechanics")]
        [AllowAnonymous]
        public IActionResult GetAllMechanics()
        {
            return Ok(_context.Mechanics.Where(m => !m.IsDeleted).ToList());
        }

        [HttpGet("service-types")]
        [AllowAnonymous]
        public IActionResult GetAllServiceTypes()
        {
            return Ok(_context.ServiceTypes.Where(st => !st.IsDeleted).ToList());
        }

    }
}