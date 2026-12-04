using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InventarioDespacho.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductPresentation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PresentationSize",
                table: "Products",
                type: "TEXT",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PresentationUnitId",
                table: "Products",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_PresentationUnitId",
                table: "Products",
                column: "PresentationUnitId");

            migrationBuilder.AddForeignKey(
                name: "FK_Products_ProductUnits_PresentationUnitId",
                table: "Products",
                column: "PresentationUnitId",
                principalTable: "ProductUnits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_ProductUnits_PresentationUnitId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_PresentationUnitId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "PresentationSize",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "PresentationUnitId",
                table: "Products");
        }
    }
}
