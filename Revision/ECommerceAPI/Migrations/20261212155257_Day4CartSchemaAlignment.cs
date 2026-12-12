using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerceAPI.Migrations;

/// <summary>
/// The configured database already has CustomerId-based Carts and CartItems
/// tables that predate this repository's migration history. Validate those
/// tables, then add only useful lookup indexes. Existing rows and tables stay.
/// </summary>
public partial class Day4CartSchemaAlignment : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'[dbo].[Carts]', N'U') IS NULL
                THROW 51000, 'Expected existing dbo.Carts table was not found; refusing to create a parallel cart schema.', 1;
            IF COL_LENGTH(N'dbo.Carts', N'CustomerId') IS NULL OR COL_LENGTH(N'dbo.Carts', N'CreatedAt') IS NULL
                THROW 51000, 'Existing dbo.Carts schema does not match the verified CustomerId model.', 1;
            IF OBJECT_ID(N'[dbo].[CartItems]', N'U') IS NULL
                THROW 51000, 'Expected existing dbo.CartItems table was not found; refusing to create a parallel cart schema.', 1;
            IF COL_LENGTH(N'dbo.CartItems', N'CartId') IS NULL OR COL_LENGTH(N'dbo.CartItems', N'ProductId') IS NULL OR COL_LENGTH(N'dbo.CartItems', N'Quantity') IS NULL
                THROW 51000, 'Existing dbo.CartItems schema does not match the verified model.', 1;
            """);

        migrationBuilder.CreateIndex(
            name: "IX_Carts_CustomerId", table: "Carts", column: "CustomerId");
        migrationBuilder.CreateIndex(
            name: "IX_CartItems_ProductId", table: "CartItems", column: "ProductId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_CartItems_ProductId", table: "CartItems");
        migrationBuilder.DropIndex(name: "IX_Carts_CustomerId", table: "Carts");
    }
}
