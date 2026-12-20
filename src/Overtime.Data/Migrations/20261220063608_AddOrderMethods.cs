using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Overtime.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderMethods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // AddPayments already created Orders.PaymentMethod with a default of Manual.

            migrationBuilder.AddColumn<int>(
                name: "ShippingMethod",
                table: "Orders",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShippingMethod",
                table: "Orders");
        }
    }
}
