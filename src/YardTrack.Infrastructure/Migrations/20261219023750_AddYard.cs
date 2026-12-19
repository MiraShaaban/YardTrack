using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YardTrack.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddYard : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "YardSlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Row = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YardSlots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SlotAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehicleId = table.Column<int>(type: "int", nullable: false),
                    YardSlotId = table.Column<int>(type: "int", nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReleasedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SlotAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SlotAssignments_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SlotAssignments_YardSlots_YardSlotId",
                        column: x => x.YardSlotId,
                        principalTable: "YardSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SlotAssignments_VehicleId",
                table: "SlotAssignments",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_SlotAssignments_VehicleId_Current",
                table: "SlotAssignments",
                column: "VehicleId",
                unique: true,
                filter: "[ReleasedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SlotAssignments_YardSlotId_Current",
                table: "SlotAssignments",
                column: "YardSlotId",
                unique: true,
                filter: "[ReleasedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_YardSlots_Row_Number",
                table: "YardSlots",
                columns: new[] { "Row", "Number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SlotAssignments");

            migrationBuilder.DropTable(
                name: "YardSlots");
        }
    }
}
