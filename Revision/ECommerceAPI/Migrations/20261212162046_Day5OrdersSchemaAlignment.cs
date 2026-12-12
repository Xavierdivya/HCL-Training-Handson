using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerceAPI.Migrations;

/// <summary>
/// The configured database already contains the Day 5 tables and constraints.
/// This migration validates that schema and adds only lookup indexes; it never
/// recreates, drops, or rewrites existing orders, items, payments, or addresses.
/// </summary>
public partial class Day5OrdersSchemaAlignment : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'[dbo].[Addresses]', N'U') IS NULL OR OBJECT_ID(N'[dbo].[Orders]', N'U') IS NULL
                OR OBJECT_ID(N'[dbo].[OrderItems]', N'U') IS NULL OR OBJECT_ID(N'[dbo].[Payments]', N'U') IS NULL
                THROW 51000, 'Expected existing Day 5 tables were not found; refusing to create parallel tables.', 1;
            IF COL_LENGTH(N'dbo.Addresses', N'CustomerId') IS NULL OR COL_LENGTH(N'dbo.Addresses', N'Street') IS NULL
                OR COL_LENGTH(N'dbo.Orders', N'CustomerId') IS NULL OR COL_LENGTH(N'dbo.Orders', N'AddressId') IS NULL
                OR COL_LENGTH(N'dbo.OrderItems', N'OrderId') IS NULL OR COL_LENGTH(N'dbo.OrderItems', N'ProductId') IS NULL
                OR COL_LENGTH(N'dbo.OrderItems', N'UnitPrice') IS NULL OR COL_LENGTH(N'dbo.Payments', N'OrderId') IS NULL
                OR COL_LENGTH(N'dbo.Payments', N'PaymentStatus') IS NULL
                THROW 51000, 'Existing Day 5 table columns do not match the verified EF model.', 1;
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Orders_Customers')
                OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Orders_Addresses')
                OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OrderItems_Orders')
                OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OrderItems_Products')
                OR NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Payments_Orders')
                THROW 51000, 'Existing Day 5 foreign keys do not match the verified relationship model.', 1;
            IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CHK_Orders_Status')
                OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CHK_OrderItems_Quantity')
                OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CHK_OrderItems_UnitPrice')
                OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CHK_Payments_Amount')
                OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CHK_Payments_Method')
                OR NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CHK_Payments_Status')
                THROW 51000, 'Existing Day 5 check constraints do not match the verified business rules.', 1;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_OrderItems_Order_Product' AND object_id = OBJECT_ID(N'dbo.OrderItems') AND is_unique = 1)
                OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ__Payments__C3905BCEE9CEA478' AND object_id = OBJECT_ID(N'dbo.Payments') AND is_unique = 1)
                THROW 51000, 'Existing Day 5 unique constraints do not match the verified model.', 1;
            """);

        migrationBuilder.CreateIndex("IX_Addresses_CustomerId", "Addresses", "CustomerId");
        migrationBuilder.CreateIndex("IX_OrderItems_ProductId", "OrderItems", "ProductId");
        migrationBuilder.CreateIndex("IX_Orders_AddressId", "Orders", "AddressId");
        migrationBuilder.CreateIndex("IX_Orders_CustomerId", "Orders", "CustomerId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_OrderItems_ProductId", "OrderItems");
        migrationBuilder.DropIndex("IX_Orders_AddressId", "Orders");
        migrationBuilder.DropIndex("IX_Orders_CustomerId", "Orders");
        migrationBuilder.DropIndex("IX_Addresses_CustomerId", "Addresses");
    }
}
