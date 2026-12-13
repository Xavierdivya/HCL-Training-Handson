
using Microsoft.EntityFrameworkCore;
using ECommerceAPI.Models;

namespace ECommerceAPI.Data
{
    public class ECommerceDbContext : DbContext
    {
        public ECommerceDbContext(
            DbContextOptions<ECommerceDbContext> options)
            : base(options)
        {
        }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Address> Addresses { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<InventoryAdjustment> InventoryAdjustments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Customer configuration
            modelBuilder.Entity<Customer>()
                .HasIndex(c => c.Email)
                .IsUnique();

            modelBuilder.Entity<Customer>()
                .Property(c => c.CreatedAt)
                .HasDefaultValueSql("GETDATE()");

            // Category configuration
            modelBuilder.Entity<Category>()
                .HasIndex(c => c.CategoryName)
                .IsUnique();

            // Category - Product: One-to-Many
            modelBuilder.Entity<Category>()
                .HasMany(c => c.Products)
                .WithOne(p => p.Category)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Product configuration
            modelBuilder.Entity<Product>()
                .Property(p => p.Price)
                .HasPrecision(10, 2);

            // User configuration
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Cart>()
                .Property(c => c.CreatedAt)
                .IsRequired(false);
            modelBuilder.Entity<Cart>()
                .HasOne(c => c.Customer)
                .WithMany()
                .HasForeignKey(c => c.CustomerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Carts_Customers");
            modelBuilder.Entity<CartItem>()
                .HasIndex(i => new { i.CartId, i.ProductId })
                .IsUnique()
                .HasDatabaseName("UQ_CartItems_Cart_Product");
            modelBuilder.Entity<CartItem>()
                .HasOne(i => i.Cart)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.CartId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_CartItems_Carts");
            modelBuilder.Entity<CartItem>()
                .HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_CartItems_Products");

            modelBuilder.Entity<Address>(entity =>
            {
                entity.ToTable("Addresses");
                entity.Property(a => a.Street).HasColumnType("varchar(150)").HasMaxLength(150);
                entity.Property(a => a.City).HasColumnType("varchar(50)").HasMaxLength(50);
                entity.Property(a => a.State).HasColumnType("varchar(50)").HasMaxLength(50);
                entity.Property(a => a.PostalCode).HasColumnType("varchar(10)").HasMaxLength(10);
                entity.HasOne(a => a.Customer).WithMany().HasForeignKey(a => a.CustomerId)
                    .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Addresses_Customers");
            });

            modelBuilder.Entity<Order>(entity =>
            {
                entity.ToTable("Orders", table => table.HasCheckConstraint("CHK_Orders_Status",
                    "[OrderStatus]='Cancelled' OR [OrderStatus]='Delivered' OR [OrderStatus]='Shipped' OR [OrderStatus]='Confirmed' OR [OrderStatus]='Pending'"));
                entity.Property(o => o.OrderDate).HasDefaultValueSql("getdate()").IsRequired(false);
                entity.Property(o => o.OrderStatus).HasColumnType("varchar(30)").HasMaxLength(30).HasDefaultValue("Pending");
                entity.HasIndex(o => o.CustomerId).HasDatabaseName("IX_Orders_CustomerId");
                entity.HasIndex(o => o.AddressId).HasDatabaseName("IX_Orders_AddressId");
                entity.HasOne(o => o.Customer).WithMany().HasForeignKey(o => o.CustomerId)
                    .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Orders_Customers");
                entity.HasOne(o => o.Address).WithMany().HasForeignKey(o => o.AddressId)
                    .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Orders_Addresses");
            });

            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.ToTable("OrderItems", table =>
                {
                    table.HasCheckConstraint("CHK_OrderItems_Quantity", "[Quantity]>(0)");
                    table.HasCheckConstraint("CHK_OrderItems_UnitPrice", "[UnitPrice]>=(0)");
                });
                entity.Property(i => i.UnitPrice).HasColumnType("decimal(10,2)").HasPrecision(10, 2);
                entity.HasIndex(i => new { i.OrderId, i.ProductId }).IsUnique()
                    .HasDatabaseName("UQ_OrderItems_Order_Product");
                entity.HasIndex(i => i.ProductId).HasDatabaseName("IX_OrderItems_ProductId");
                entity.HasOne(i => i.Order).WithMany(o => o.Items).HasForeignKey(i => i.OrderId)
                    .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_OrderItems_Orders");
                entity.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId)
                    .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_OrderItems_Products");
            });

            modelBuilder.Entity<Payment>(entity =>
            {
                entity.ToTable("Payments", table =>
                {
                    table.HasCheckConstraint("CHK_Payments_Amount", "[Amount]>=(0)");
                    table.HasCheckConstraint("CHK_Payments_Method", "[PaymentMethod]='COD' OR [PaymentMethod]='NetBanking' OR [PaymentMethod]='Card' OR [PaymentMethod]='UPI'");
                    table.HasCheckConstraint("CHK_Payments_Status", "[PaymentStatus]='Refunded' OR [PaymentStatus]='Failed' OR [PaymentStatus]='Success' OR [PaymentStatus]='Pending'");
                });
                entity.Property(p => p.Amount).HasColumnType("decimal(10,2)").HasPrecision(10, 2);
                entity.Property(p => p.PaymentMethod).HasColumnType("varchar(30)").HasMaxLength(30);
                entity.Property(p => p.PaymentStatus).HasColumnType("varchar(30)").HasMaxLength(30).HasDefaultValue("Pending");
                entity.Property(p => p.PaymentDate).HasDefaultValueSql("getdate()").IsRequired(false);
                entity.HasIndex(p => p.OrderId).IsUnique().HasDatabaseName("UQ__Payments__C3905BCEE9CEA478");
                entity.HasOne(p => p.Order).WithOne(o => o.Payment).HasForeignKey<Payment>(p => p.OrderId)
                    .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Payments_Orders");
            });

            modelBuilder.Entity<InventoryAdjustment>(entity =>
            {
                entity.ToTable("Inventory", table =>
                {
                    table.HasCheckConstraint("CHK_Inventory_QuantityChange", "[QuantityChange] <> 0");
                    table.HasCheckConstraint("CHK_Inventory_QuantityAfter", "[QuantityAfter] >= 0");
                });
                entity.HasKey(i => i.InventoryId);
                entity.Property(i => i.Reason).HasMaxLength(250).IsRequired();
                entity.Property(i => i.AdjustedBy).HasMaxLength(100).IsRequired();
                entity.Property(i => i.AdjustedAt).HasDefaultValueSql("getutcdate()");
                entity.HasIndex(i => new { i.ProductId, i.AdjustedAt });
                entity.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId)
                    .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Inventory_Products");
            });
        }
    }
}
