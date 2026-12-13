using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerceAPI.Migrations
{
    /// <inheritdoc />
    public partial class Day6InventoryAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF OBJECT_ID(N'[dbo].[Inventory]', N'U') IS NOT NULL THROW 51000, 'Inventory already exists. Inspect and align the existing table before applying this migration.', 1;");

            migrationBuilder.CreateTable(
                name: "Inventory",
                columns: table => new
                {
                    InventoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    QuantityChange = table.Column<int>(type: "int", nullable: false),
                    QuantityAfter = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    AdjustedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AdjustedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "getutcdate()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inventory", x => x.InventoryId);
                    table.CheckConstraint("CHK_Inventory_QuantityAfter", "[QuantityAfter] >= 0");
                    table.CheckConstraint("CHK_Inventory_QuantityChange", "[QuantityChange] <> 0");
                    table.ForeignKey(
                        name: "FK_Inventory_Products",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Inventory_ProductId_AdjustedAt",
                table: "Inventory",
                columns: new[] { "ProductId", "AdjustedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Keep the adjustment history if this migration is rolled back.
            // Inventory records are business audit data and must not be dropped.
        }
    }
}
