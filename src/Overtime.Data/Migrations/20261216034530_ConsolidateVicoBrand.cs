using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Overtime.Data.Migrations
{
    /// <inheritdoc />
    public partial class ConsolidateVicoBrand : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [Products] SET [BrandId] = 1 WHERE [BrandId] = 26");

            migrationBuilder.DeleteData(
                table: "Brands",
                keyColumn: "Id",
                keyValue: 26);

            migrationBuilder.UpdateData(
                table: "Brands",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DisplayOrder", "LogoUrl", "Name", "Slug" },
                values: new object[] { 25, "assets/images/brands/vico-logo.svg", "Vico", "vico" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // After the merge we cannot distinguish products that originally used brand 26.
            migrationBuilder.UpdateData(
                table: "Brands",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "DisplayOrder", "LogoUrl", "Name", "Slug" },
                values: new object[] { 0, null, "اورتایم", "overtime" });

            migrationBuilder.InsertData(
                table: "Brands",
                columns: new[] { "Id", "DisplayOrder", "LogoUrl", "Name", "Slug" },
                values: new object[] { 26, 25, "assets/images/brands/vico-logo.svg", "Vico", "vico" });
        }
    }
}
