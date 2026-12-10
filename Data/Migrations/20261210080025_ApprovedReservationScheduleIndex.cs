using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Campusync.Data.Migrations
{
    /// <inheritdoc />
    public partial class ApprovedReservationScheduleIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reservations_RoomId",
                table: "Reservations");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_RoomId_Status_StartAt_EndAt",
                table: "Reservations",
                columns: new[] { "RoomId", "Status", "StartAt", "EndAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reservations_RoomId_Status_StartAt_EndAt",
                table: "Reservations");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_RoomId",
                table: "Reservations",
                column: "RoomId");
        }
    }
}
