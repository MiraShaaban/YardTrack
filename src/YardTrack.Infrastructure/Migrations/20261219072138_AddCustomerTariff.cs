using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace YardTrack.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerTariff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "Customers",
                type: "char(3)",
                unicode: false,
                fixedLength: true,
                maxLength: 3,
                nullable: false,
                defaultValue: "USD"); // edited by hand: tariff for existing customers

            migrationBuilder.AddColumn<decimal>(
                name: "DailyRate",
                table: "Customers",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 10.00m); // edited by hand: tariff for existing customers

            migrationBuilder.AddColumn<int>(
                name: "FreeDays",
                table: "Customers",
                type: "int",
                nullable: false,
                defaultValue: 5); // edited by hand: tariff for existing customers

            migrationBuilder.AddCheckConstraint(
                name: "CK_Customers_Currency",
                table: "Customers",
                sql: "[Currency] COLLATE Latin1_General_BIN LIKE '[A-Z][A-Z][A-Z]'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Customers_DailyRate",
                table: "Customers",
                sql: "[DailyRate] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Customers_FreeDays",
                table: "Customers",
                sql: "[FreeDays] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Customers_Currency",
                table: "Customers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Customers_DailyRate",
                table: "Customers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Customers_FreeDays",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "DailyRate",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "FreeDays",
                table: "Customers");
        }
    }
}
