using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BookingService.cs.Migrations
{
    /// <inheritdoc />
    public partial class addedservicetypeid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BookedServiceType",
                table: "Bookings");

            migrationBuilder.AddColumn<int>(
                name: "ServiceTypeId",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ServiceTypeId",
                table: "Bookings");

            migrationBuilder.AddColumn<string>(
                name: "BookedServiceType",
                table: "Bookings",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }
    }
}
