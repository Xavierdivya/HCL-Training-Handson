using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PharmacyOrdering.Api.Models;

namespace PharmacyOrdering.Api.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<MedicineCategory> MedicineCategories => Set<MedicineCategory>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<MedicineBatch> MedicineBatches => Set<MedicineBatch>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<DeliveryAddress> DeliveryAddresses => Set<DeliveryAddress>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // MedicineCategory
        builder.Entity<MedicineCategory>(entity =>
        {
            entity.HasIndex(c => c.Name).IsUnique();
            entity.HasIndex(c => c.Slug).IsUnique();
        });

        // Medicine
        builder.Entity<Medicine>(entity =>
        {
            entity.HasIndex(m => m.SKU).IsUnique();
            entity.HasIndex(m => m.Name);
            entity.HasIndex(m => m.GenericName);
            entity.HasIndex(m => m.BrandName);
            entity.HasIndex(m => new { m.CategoryId, m.IsActive });

            entity.Property(m => m.Price).HasPrecision(18, 2);

            entity.HasOne(m => m.Category)
                .WithMany(c => c.Medicines)
                .HasForeignKey(m => m.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // MedicineBatch
        builder.Entity<MedicineBatch>(entity =>
        {
            entity.HasIndex(b => new { b.MedicineId, b.BatchNumber }).IsUnique();
            entity.HasIndex(b => new { b.MedicineId, b.ExpiryDate, b.IsActive });

            entity.Property(b => b.RowVersion).IsRowVersion();

            entity.HasOne(b => b.Medicine)
                .WithMany(m => m.Batches)
                .HasForeignKey(b => b.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Cart
        builder.Entity<Cart>(entity =>
        {
            entity.HasIndex(c => c.UserId).IsUnique();

            entity.HasOne(c => c.User)
                .WithOne(u => u.Cart)
                .HasForeignKey<Cart>(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // CartItem
        builder.Entity<CartItem>(entity =>
        {
            entity.HasIndex(ci => new { ci.CartId, ci.MedicineId }).IsUnique();

            entity.HasOne(ci => ci.Cart)
                .WithMany(c => c.Items)
                .HasForeignKey(ci => ci.CartId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ci => ci.Medicine)
                .WithMany(m => m.CartItems)
                .HasForeignKey(ci => ci.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Prescription
        builder.Entity<Prescription>(entity =>
        {
            entity.HasIndex(p => p.ReferenceNumber).IsUnique();
            entity.HasIndex(p => new { p.UserId, p.UploadedAt });
            entity.HasIndex(p => p.Status);

            entity.HasOne(p => p.User)
                .WithMany(u => u.Prescriptions)
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.ReviewedByUser)
                .WithMany(u => u.ReviewedPrescriptions)
                .HasForeignKey(p => p.ReviewedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // DeliveryAddress
        builder.Entity<DeliveryAddress>(entity =>
        {
            entity.HasIndex(a => new { a.UserId, a.IsDeleted });

            entity.HasOne(a => a.User)
                .WithMany(u => u.DeliveryAddresses)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Order
        builder.Entity<Order>(entity =>
        {
            entity.HasIndex(o => o.OrderNumber).IsUnique();
            entity.HasIndex(o => new { o.UserId, o.OrderDate });
            entity.HasIndex(o => o.OrderStatus);

            entity.Property(o => o.TotalAmount).HasPrecision(18, 2);

            entity.HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.DeliveryAddress)
                .WithMany(a => a.Orders)
                .HasForeignKey(o => o.DeliveryAddressId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(o => o.Prescription)
                .WithMany(p => p.Orders)
                .HasForeignKey(o => o.PrescriptionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // OrderItem
        builder.Entity<OrderItem>(entity =>
        {
            entity.Property(oi => oi.UnitPrice).HasPrecision(18, 2);
            entity.Property(oi => oi.SubTotal).HasPrecision(18, 2);

            entity.HasOne(oi => oi.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(oi => oi.Medicine)
                .WithMany(m => m.OrderItems)
                .HasForeignKey(oi => oi.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Payment
        builder.Entity<Payment>(entity =>
        {
            entity.HasIndex(p => p.OrderId).IsUnique();
            entity.Property(p => p.Amount).HasPrecision(18, 2);

            entity.HasOne(p => p.Order)
                .WithOne(o => o.Payment)
                .HasForeignKey<Payment>(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // InventoryTransaction
        builder.Entity<InventoryTransaction>(entity =>
        {
            entity.HasIndex(t => new { t.MedicineId, t.CreatedAt });

            entity.HasOne(t => t.Medicine)
                .WithMany(m => m.InventoryTransactions)
                .HasForeignKey(t => t.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Batch)
                .WithMany(b => b.InventoryTransactions)
                .HasForeignKey(t => t.BatchId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Order)
                .WithMany(o => o.InventoryTransactions)
                .HasForeignKey(t => t.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.PerformedByUser)
                .WithMany()
                .HasForeignKey(t => t.PerformedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
