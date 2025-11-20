
using Microsoft.AspNetCore.Authentication.JwtBearer;

using Microsoft.EntityFrameworkCore;

using Microsoft.IdentityModel.Tokens;

using System.Text;

using UserService.Data;

using UserService.Models;



var builder = WebApplication.CreateBuilder(args);



// Database

builder.Services.AddDbContext<UserDbContext>(options =>

    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Role-based Authorization

builder.Services.AddAuthorization(options =>

{

    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));

});

// Controllers & Swagger

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen();

// CORS for React

builder.Services.AddCors(options =>

{

    options.AddPolicy("AllowReactApp",

        policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());

});

// JWT Authentication

var jwtSettings = builder.Configuration.GetSection("Jwt");

var key = jwtSettings["Key"];

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)

    .AddJwtBearer(options =>

    {

        options.TokenValidationParameters = new TokenValidationParameters

        {

            ValidateIssuer = true,

            ValidateAudience = true,

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtSettings["Issuer"],

            ValidAudience = jwtSettings["Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))

        };

    });

var app = builder.Build();

if (app.Environment.IsDevelopment())

{

    app.UseSwagger();

    app.UseSwaggerUI();

}

using (var scope = app.Services.CreateScope())

{

    var context = scope.ServiceProvider.GetRequiredService<UserDbContext>();

    // Apply migrations

    context.Database.Migrate();

    // Seed Admin user if not exists

    var adminExists = context.Users.Any(u => u.Role != null && u.Role == "Admin");

    if (!adminExists)

    {

        context.Users.Add(new User

        {

            Name = "Admin",

            Email = "admin@example.com",

            Phone = "9999999999", // ✅ A

            Address = "System",

            PasswordHash = "admin123", // Hash in production

            Role = "Admin",

            RegistrationDate = DateTime.Now

        });

        context.SaveChanges();

    }

}

app.UseCors("AllowReactApp");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
