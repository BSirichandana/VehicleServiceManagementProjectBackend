using InvoiceService.cs.Data;
using InvoiceService.cs.DTOs;
using InvoiceService.cs.Migrations;
using InvoiceService.cs.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Text.Json;

namespace InvoiceService.cs.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class InvoiceController : ControllerBase
    {
        private readonly InvoiceDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public InvoiceController(InvoiceDbContext context, IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }
        [HttpGet("user")]
        [Authorize(Roles = "User")]
        public async Task<IActionResult> GetUserInvoices()
        {
            var userIdClaim = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();
            int userId = int.Parse(userIdClaim);//source: JWT token from currently logged-in user

            var client = _httpClientFactory.CreateClient();
            var token = Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Split(" ").Last());

            var bookingServiceUrl = _configuration["ServiceUrls:BookingService"];
            var userInvoices = new List<InvoiceDto>();

            foreach (var invoice in _context.Invoices)
            {
                var bookingResponse = await client.GetAsync($"{bookingServiceUrl}/{invoice.BookingId}");
                if (!bookingResponse.IsSuccessStatusCode) continue;
                var booking = await bookingResponse.Content.ReadFromJsonAsync<JsonElement>();
                int bookingUserId = booking.TryGetProperty("userId", out var uProp) ? uProp.GetInt32() : 0;

                if (bookingUserId == userId)
                {
                    userInvoices.Add(new InvoiceDto
                    {
                        InvoiceId = invoice.InvoiceId,
                        BookingId = invoice.BookingId,
                        ServiceType = invoice.ServiceTypeName,
                        TotalAmount = invoice.TotalAmount,
                        PaymentStatus = invoice.PaymentStatus,
                        CreatedDate = invoice.CreatedDate
                    });
                }
            }

            return Ok(userInvoices);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateInvoice([FromBody] Invoice invoice)
        {


            //Prevent duplicate invoices
            if (_context.Invoices.Any(i => i.BookingId == invoice.BookingId))
                return BadRequest("Invoice already exists for this booking.");

            var client = _httpClientFactory.CreateClient();

            // Forward JWT token
            var token = Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Split(" ").Last());

            var bookingServiceUrl = _configuration["ServiceUrls:BookingService"];
            var userServiceUrl = _configuration["ServiceUrls:UserService"];
            var vehicleServiceUrl = _configuration["ServiceUrls:VehicleService"];
            var serviceCenterUrl = _configuration["ServiceUrls:ServiceCenterService"];
            var serviceTypeUrl = _configuration["ServiceUrls:ServiceTypeService"];

            //Fetch booking details
            var bookingResponse = await client.GetAsync($"{bookingServiceUrl}/{invoice.BookingId}");
            if (!bookingResponse.IsSuccessStatusCode)
                return BadRequest("Invalid Booking ID");

            var booking = await bookingResponse.Content.ReadFromJsonAsync<JsonElement>();
            int userId = booking.TryGetProperty("userId", out var uProp) ? uProp.GetInt32() : 0;
            int vehicleId = booking.TryGetProperty("vehicleId", out var vProp) ? vProp.GetInt32() : 0;
            int serviceCenterId = booking.TryGetProperty("serviceCenterId", out var scProp) ? scProp.GetInt32() : 0;
            int serviceTypeId = booking.TryGetProperty("serviceTypeId", out var stProp) ? stProp.GetInt32() : 0;

            //Fetch service type details
            var serviceTypeResponse = await client.GetAsync($"{serviceCenterUrl}/service-type/{serviceTypeId}");
            if (!serviceTypeResponse.IsSuccessStatusCode)
                return BadRequest("Service Type not found");

            var serviceType = await serviceTypeResponse.Content.ReadFromJsonAsync<JsonElement>();

            invoice.ServiceTypeId = serviceTypeId;
            invoice.ServiceTypeName = serviceType.TryGetProperty("description", out var descProp) ? descProp.GetString() : "Unknown";
            invoice.TotalAmount = serviceType.TryGetProperty("price", out var priceProp) ? priceProp.GetDecimal() : 0;
            invoice.CreatedDate = DateTime.UtcNow;

            _context.Invoices.Add(invoice);
            await _context.SaveChangesAsync();

            //Fetch user and vehicle for enriched response
            var userResponse = await client.GetAsync($"{userServiceUrl}/{userId}");
            var user = await userResponse.Content.ReadFromJsonAsync<JsonElement>();

            var vehicleResponse = await client.GetAsync($"{vehicleServiceUrl}/{vehicleId}");
            var vehicle = await vehicleResponse.Content.ReadFromJsonAsync<JsonElement>();

            var serviceCenterResponse = await client.GetAsync($"{serviceCenterUrl}/center/{serviceCenterId}");
            var serviceCenter = await serviceCenterResponse.Content.ReadFromJsonAsync<JsonElement>();

            return Ok(new
            {
                invoice.InvoiceId,
                invoice.BookingId,
                invoice.ServiceTypeId,
                invoice.ServiceTypeName,
                invoice.TotalAmount,
                invoice.PaymentStatus,
                invoice.CreatedDate,
                ServiceCenterName = serviceCenter.TryGetProperty("name", out var scNameProp) ? scNameProp.GetString() : "",
                VehicleName = vehicle.TryGetProperty("model", out var modelProp) ? modelProp.GetString() : "",
                VehicleNumber = vehicle.TryGetProperty("registrationNumber", out var numberProp) ? numberProp.GetString() : "",
                UserName = user.TryGetProperty("name", out var uname) ? uname.GetString() : "",
                Email = user.TryGetProperty("email", out var emailProp) ? emailProp.GetString() : ""
            });
        }

        //Invoice by ID (User or Admin)
        [HttpGet("{id}")]
        [Authorize]
        public async Task<IActionResult> GetInvoiceById(int id)
        {
            var invoice = _context.Invoices.Find(id);
            if (invoice == null) return NotFound();

            var client = _httpClientFactory.CreateClient();

            // Forward JWT token for downstream services(like booking,user,vehicle services to authenticate user)
            var token = Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Split(" ").Last());

            var bookingServiceUrl = _configuration["ServiceUrls:BookingService"];
            var userServiceUrl = _configuration["ServiceUrls:UserService"];
            var vehicleServiceUrl = _configuration["ServiceUrls:VehicleService"];
            var serviceCenterUrl = _configuration["ServiceUrls:ServiceCenterService"];

            // Fetch booking details
            var bookingResponse = await client.GetAsync($"{bookingServiceUrl}/{invoice.BookingId}");
            if (!bookingResponse.IsSuccessStatusCode) return NotFound("Booking not found");
            var booking = await bookingResponse.Content.ReadFromJsonAsync<JsonElement>();

            int userId = booking.TryGetProperty("userId", out var uProp) ? uProp.GetInt32() : 0;
            int vehicleId = booking.TryGetProperty("vehicleId", out var vProp) ? vProp.GetInt32() : 0;
            int serviceCenterId = booking.TryGetProperty("serviceCenterId", out var scProp) ? scProp.GetInt32() : 0;
            int serviceTypeId = booking.TryGetProperty("serviceTypeId", out var stProp) ? stProp.GetInt32() : 0;
            DateTime date = booking.TryGetProperty("date", out var dateProp) ? dateProp.GetDateTime() : DateTime.MinValue;
            string timeSlot = booking.TryGetProperty("timeSlot", out var timeProp) ? timeProp.GetString() : "";

            //Fetch user details
            var userResponse = await client.GetAsync($"{userServiceUrl}/{userId}");
            var user = await userResponse.Content.ReadFromJsonAsync<JsonElement>();

            //Fetch vehicle details
            var vehicleResponse = await client.GetAsync($"{vehicleServiceUrl}/{vehicleId}");
            var vehicle = await vehicleResponse.Content.ReadFromJsonAsync<JsonElement>();

            //Fetch service center details
            var serviceCenterResponse = await client.GetAsync($"{serviceCenterUrl}/center/{serviceCenterId}");
            var serviceCenter = await serviceCenterResponse.Content.ReadFromJsonAsync<JsonElement>();

            //Fetch service type details
            var serviceTypeResponse = await client.GetAsync($"{serviceCenterUrl}/service-type/{serviceTypeId}");
            var serviceType = await serviceTypeResponse.Content.ReadFromJsonAsync<JsonElement>();

           
            var dto = new InvoiceDto
            {
                InvoiceId = invoice.InvoiceId,
                BookingId = invoice.BookingId,
                UserName = user.TryGetProperty("name", out var uname) ? uname.GetString() : "",
                Email = user.TryGetProperty("email", out var emailProp) ? emailProp.GetString() : "",
                VehicleName = vehicle.TryGetProperty("model", out var modelProp) ? modelProp.GetString() : "",
                VehicleNumber = vehicle.TryGetProperty("registrationNumber", out var numberProp) ? numberProp.GetString() : "",
                ServiceCenterName = serviceCenter.TryGetProperty("name", out var scNameProp) ? scNameProp.GetString() : "",
                ServiceType = serviceType.TryGetProperty("description", out var descProp) ? descProp.GetString() : "Unknown",
                Date = date,
                TimeSlot = timeSlot,
                TotalAmount = invoice.TotalAmount,
                PaymentStatus = invoice.PaymentStatus,
                CreatedDate = invoice.CreatedDate
            };

            return Ok(dto);
        }

        [HttpGet("byBooking/{bookingId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetInvoiceByBookingId(int bookingId)
        {
            var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.BookingId == bookingId);
            if (invoice == null)
                return NotFound("Invoice not found for this booking ID.");

            return Ok(invoice);
        }

        [HttpPut("{invoiceId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateInvoice(int invoiceId, [FromBody] Invoice updatedInvoice)
        {
            var existingInvoice = await _context.Invoices.FindAsync(invoiceId);
            if (existingInvoice == null)
                return NotFound("Invoice not found.");

            // Update fields
            existingInvoice.PaymentStatus = updatedInvoice.PaymentStatus;
            existingInvoice.TotalAmount = updatedInvoice.TotalAmount;
            existingInvoice.ServiceTypeId = updatedInvoice.ServiceTypeId;
            existingInvoice.ServiceTypeName = updatedInvoice.ServiceTypeName;

            await _context.SaveChangesAsync();
            return Ok(existingInvoice);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAllInvoices()
        {
            var invoices = _context.Invoices.ToList();
            var client = _httpClientFactory.CreateClient();

            // Forward JWT token
            var token = Request.Headers["Authorization"].ToString();
            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Split(" ").Last());

            var bookingServiceUrl = _configuration["ServiceUrls:BookingService"];
            var userServiceUrl = _configuration["ServiceUrls:UserService"];
            var vehicleServiceUrl = _configuration["ServiceUrls:VehicleService"];
            var serviceCenterUrl = _configuration["ServiceUrls:ServiceCenterService"];

            var enrichedInvoices = new List<InvoiceDto>();

            foreach (var invoice in invoices)
            {
                // Fetch booking details
                var bookingResponse = await client.GetAsync($"{bookingServiceUrl}/{invoice.BookingId}");
                if (!bookingResponse.IsSuccessStatusCode) continue;

                var booking = await bookingResponse.Content.ReadFromJsonAsync<JsonElement>();
                int userId = booking.TryGetProperty("userId", out var uProp) ? uProp.GetInt32() : 0;
                int vehicleId = booking.TryGetProperty("vehicleId", out var vProp) ? vProp.GetInt32() : 0;
                int serviceCenterId = booking.TryGetProperty("serviceCenterId", out var scProp) ? scProp.GetInt32() : 0;
                int serviceTypeId = booking.TryGetProperty("serviceTypeId", out var stProp) ? stProp.GetInt32() : 0;
                DateTime date = booking.TryGetProperty("date", out var dateProp) ? dateProp.GetDateTime() : DateTime.MinValue;
                string timeSlot = booking.TryGetProperty("timeSlot", out var timeProp) ? timeProp.GetString() : "";

                // Fetch user details
                var userResponse = await client.GetAsync($"{userServiceUrl}/{userId}");
                var user = await userResponse.Content.ReadFromJsonAsync<JsonElement>();

                // Fetch vehicle details
                var vehicleResponse = await client.GetAsync($"{vehicleServiceUrl}/{vehicleId}");
                var vehicle = await vehicleResponse.Content.ReadFromJsonAsync<JsonElement>();

                // Fetch service center details
                var serviceCenterResponse = await client.GetAsync($"{serviceCenterUrl}/center/{serviceCenterId}");
                var serviceCenter = await serviceCenterResponse.Content.ReadFromJsonAsync<JsonElement>();

                // Fetch service type details
                var serviceTypeResponse = await client.GetAsync($"{serviceCenterUrl}/service-type/{serviceTypeId}");
                var serviceType = await serviceTypeResponse.Content.ReadFromJsonAsync<JsonElement>();

                enrichedInvoices.Add(new InvoiceDto
                {
                    InvoiceId = invoice.InvoiceId,
                    BookingId = invoice.BookingId,
                    UserName = user.TryGetProperty("name", out var uname) ? uname.GetString() : "",
                    Email = user.TryGetProperty("email", out var emailProp) ? emailProp.GetString() : "",
                    VehicleName = vehicle.TryGetProperty("model", out var modelProp) ? modelProp.GetString() : "",
                    VehicleNumber = vehicle.TryGetProperty("registrationNumber", out var numberProp) ? numberProp.GetString() : "",
                    ServiceCenterName = serviceCenter.TryGetProperty("name", out var scNameProp) ? scNameProp.GetString() : "",
                    ServiceType = serviceType.TryGetProperty("description", out var descProp) ? descProp.GetString() : "Unknown",
                    Date = date,
                    TimeSlot = timeSlot,
                    TotalAmount = invoice.TotalAmount,
                    PaymentStatus = invoice.PaymentStatus,
                    CreatedDate = invoice.CreatedDate
                });
            }

            return Ok(enrichedInvoices);
        }
    }
}