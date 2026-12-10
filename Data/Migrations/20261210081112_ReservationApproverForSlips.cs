using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Campusync.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReservationApproverForSlips : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ApprovedByUserId",
                table: "Reservations",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_ApprovedByUserId",
                table: "Reservations",
                column: "ApprovedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Reservations_Users_ApprovedByUserId",
                table: "Reservations",
                column: "ApprovedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reservations_Users_ApprovedByUserId",
                table: "Reservations");

            migrationBuilder.DropIndex(
                name: "IX_Reservations_ApprovedByUserId",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "Reservations");
        }
    }
}
