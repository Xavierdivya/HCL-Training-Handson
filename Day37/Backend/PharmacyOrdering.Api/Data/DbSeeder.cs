using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;

namespace PharmacyOrdering.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Ensure application roles exist
        string[] roles = { "Admin", "Pharmacist", "Customer" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create role {role}: " +
                        string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                }
            }
        }

        // 2. Seed Admin account from User Secrets / Environment Configuration
        await EnsureUserWithRoleAsync(
            userManager,
            configuration["AdminBootstrap:Email"],
            configuration["AdminBootstrap:Password"],
            configuration["AdminBootstrap:FullName"],
            "Admin",
            required: true);

        // 3. Optionally seed initial Pharmacist account from User Secrets if configured
        await EnsureUserWithRoleAsync(
            userManager,
            configuration["PharmacistBootstrap:Email"],
            configuration["PharmacistBootstrap:Password"],
            configuration["PharmacistBootstrap:FullName"],
            "Pharmacist",
            required: false);

        // 4. Seed initial categories & medicines if database has no categories yet
        if (!await dbContext.MedicineCategories.AnyAsync())
        {
            await SeedCatalogAsync(dbContext);
        }
    }

    private static async Task EnsureUserWithRoleAsync(
        UserManager<ApplicationUser> userManager,
        string? email,
        string? password,
        string? fullName,
        string role,
        bool required)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fullName))
        {
            if (required)
            {
                throw new InvalidOperationException(
                    $"{role} bootstrap configuration is incomplete. Configure {role}Bootstrap:Email, Password and FullName using User Secrets.");
            }
            return;
        }

        var normalizedEmail = email.Trim();
        var user = await userManager.FindByEmailAsync(normalizedEmail);

        if (user == null)
        {
            user = new ApplicationUser
            {
                FullName = fullName.Trim(),
                UserName = normalizedEmail,
                Email = normalizedEmail,
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create {role}: " +
                    string.Join(", ", createResult.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var addRoleResult = await userManager.AddToRoleAsync(user, role);
            if (!addRoleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not assign {role} role: " +
                    string.Join(", ", addRoleResult.Errors.Select(e => e.Description)));
            }
        }
    }

    private static async Task SeedCatalogAsync(ApplicationDbContext db)
    {
        var categories = new List<MedicineCategory>
        {
            new() { Name = "Tablets and Capsules", Slug = "tablets-and-capsules", Description = "Oral solid formulations including tablets, caplets, and capsules.", IconName = "pill" },
            new() { Name = "Vitamins and Supplements", Slug = "vitamins-and-supplements", Description = "Daily vitamins, minerals, and nutritional supplements.", IconName = "sparkles" },
            new() { Name = "Personal Care", Slug = "personal-care", Description = "Dermatological washes, oral hygiene, and daily personal care.", IconName = "shield" },
            new() { Name = "Healthcare Devices", Slug = "healthcare-devices", Description = "Home monitoring instruments such as thermometers and BP monitors.", IconName = "activity" },
            new() { Name = "First Aid", Slug = "first-aid", Description = "Bandages, antiseptics, gauze, and wound-care essentials.", IconName = "cross" },
            new() { Name = "Baby Care", Slug = "baby-care", Description = "Gentle skincare, hydration, and infant care essentials.", IconName = "heart" },
            new() { Name = "Wellness Products", Slug = "wellness-products", Description = "Electrolytes, herbal teas, and general wellness supplies.", IconName = "leaf" }
        };

        db.MedicineCategories.AddRange(categories);
        await db.SaveChangesAsync();

        var catBySlug = categories.ToDictionary(c => c.Slug, c => c.CategoryId);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var medicines = new List<Medicine>
        {
            new()
            {
                Name = "Paracetamol 500mg Caplets (Pack of 20)",
                GenericName = "Acetaminophen / Paracetamol",
                BrandName = "MediRelief",
                Description = "Over-the-counter analgesic and antipyretic caplets packaged in tamper-evident blister strips.",
                CategoryId = catBySlug["tablets-and-capsules"],
                SKU = "MED-TAB-001",
                Price = 4.99m,
                IsPrescriptionRequired = false,
                IsFeatured = true,
                IsPopular = true,
                LowStockThreshold = 15
            },
            new()
            {
                Name = "Amoxicillin 500mg Capsules (Strip of 10)",
                GenericName = "Amoxicillin Trihydrate",
                BrandName = "BioCure",
                Description = "Prescription-only broad-spectrum beta-lactam capsule pack. Requires valid pharmacist-verified prescription.",
                CategoryId = catBySlug["tablets-and-capsules"],
                SKU = "MED-RX-002",
                Price = 14.50m,
                IsPrescriptionRequired = true,
                IsFeatured = true,
                IsPopular = false,
                LowStockThreshold = 10
            },
            new()
            {
                Name = "Atorvastatin 20mg Film-Coated Tablets (30 Count)",
                GenericName = "Atorvastatin Calcium",
                BrandName = "CardioGuard",
                Description = "Prescription-only lipid-lowering tablet pack dispensed upon pharmacist prescription verification.",
                CategoryId = catBySlug["tablets-and-capsules"],
                SKU = "MED-RX-003",
                Price = 22.00m,
                IsPrescriptionRequired = true,
                IsFeatured = false,
                IsPopular = true,
                LowStockThreshold = 10
            },
            new()
            {
                Name = "Vitamin D3 2000 IU Softgels (60 Count)",
                GenericName = "Cholecalciferol",
                BrandName = "SunVital",
                Description = "Dietary Vitamin D3 softgel supplement in cold-pressed carrier oil.",
                CategoryId = catBySlug["vitamins-and-supplements"],
                SKU = "MED-VIT-004",
                Price = 12.75m,
                IsPrescriptionRequired = false,
                IsFeatured = true,
                IsPopular = true,
                LowStockThreshold = 12
            },
            new()
            {
                Name = "Multivitamin & Zinc Daily Complex (30 Tablets)",
                GenericName = "Multivitamin with Zinc",
                BrandName = "VitalCore",
                Description = "Balanced daily micronutrient formulation with B-complex, Vitamin C, and Zinc.",
                CategoryId = catBySlug["vitamins-and-supplements"],
                SKU = "MED-VIT-005",
                Price = 16.40m,
                IsPrescriptionRequired = false,
                IsFeatured = false,
                IsPopular = true,
                LowStockThreshold = 10
            },
            new()
            {
                Name = "Gentle Hydrating Derma Cleanser 250ml",
                GenericName = "Ceramide Skin Cleanser",
                BrandName = "DermaPure",
                Description = "Fragrance-free, pH-balanced daily skin cleanser suitable for sensitive skin.",
                CategoryId = catBySlug["personal-care"],
                SKU = "MED-PC-006",
                Price = 11.20m,
                IsPrescriptionRequired = false,
                IsFeatured = true,
                IsPopular = false,
                LowStockThreshold = 8
            },
            new()
            {
                Name = "Digital Upper-Arm Blood Pressure Monitor",
                GenericName = "Automated Oscillometric Sphygmomanometer",
                BrandName = "CareTrack",
                Description = "Digital home blood pressure monitor with adjustable standard cuff and memory recall.",
                CategoryId = catBySlug["healthcare-devices"],
                SKU = "MED-DEV-007",
                Price = 49.90m,
                IsPrescriptionRequired = false,
                IsFeatured = true,
                IsPopular = true,
                LowStockThreshold = 5
            },
            new()
            {
                Name = "Infrared Non-Contact Thermometer",
                GenericName = "Digital Infrared Thermometer",
                BrandName = "CareTrack",
                Description = "Fast-read digital infrared thermometer with backlit display.",
                CategoryId = catBySlug["healthcare-devices"],
                SKU = "MED-DEV-008",
                Price = 29.50m,
                IsPrescriptionRequired = false,
                IsFeatured = false,
                IsPopular = true,
                LowStockThreshold = 5
            },
            new()
            {
                Name = "Sterile First Aid Dressing & Antiseptic Kit",
                GenericName = "Adhesive Bandages & Povidone-Iodine Swabs",
                BrandName = "SafeAid",
                Description = "Compact 42-piece home and travel first-aid kit with sterile gauze pads and antiseptic wipes.",
                CategoryId = catBySlug["first-aid"],
                SKU = "MED-FA-009",
                Price = 15.00m,
                IsPrescriptionRequired = false,
                IsFeatured = true,
                IsPopular = true,
                LowStockThreshold = 10
            },
            new()
            {
                Name = "Mild Baby Barrier Cream 100g",
                GenericName = "Zinc Oxide Topical Cream",
                BrandName = "LittleCloud",
                Description = "Hypoallergenic protective barrier cream formulated without parabens or dyes.",
                CategoryId = catBySlug["baby-care"],
                SKU = "MED-BC-010",
                Price = 8.95m,
                IsPrescriptionRequired = false,
                IsFeatured = false,
                IsPopular = false,
                LowStockThreshold = 10
            },
            new()
            {
                Name = "Oral Rehydration Electrolyte Sachets (Box of 10)",
                GenericName = "Sodium Citrate & Dextrose ORS",
                BrandName = "HydraPlus",
                Description = "WHO-aligned oral rehydration salts in single-serve citrus sachets.",
                CategoryId = catBySlug["wellness-products"],
                SKU = "MED-WEL-011",
                Price = 7.50m,
                IsPrescriptionRequired = false,
                IsFeatured = false,
                IsPopular = true,
                LowStockThreshold = 15
            },
            new()
            {
                Name = "Restricted Schedule Controlled Analgesic (Special Auth Only)",
                GenericName = "Schedule Controlled Formulation",
                BrandName = "RegulatedRx",
                Description = "Subject to special regulatory authorization and in-person pharmacy verification; unavailable for self-service online checkout.",
                CategoryId = catBySlug["tablets-and-capsules"],
                SKU = "MED-AUTH-012",
                Price = 35.00m,
                IsPrescriptionRequired = true,
                RequiresSpecialAuthorization = true,
                IsFeatured = false,
                IsPopular = false,
                LowStockThreshold = 5
            }
        };

        db.Medicines.AddRange(medicines);
        await db.SaveChangesAsync();

        var batches = new List<MedicineBatch>();
        var transactions = new List<InventoryTransaction>();

        for (int i = 0; i < medicines.Count; i++)
        {
            var med = medicines[i];
            var qty = i == 7 ? 4 : 60; // Make thermometer low-stock (4 <= threshold 5) so Admin low-stock alerts are immediately visible
            var batch = new MedicineBatch
            {
                MedicineId = med.MedicineId,
                BatchNumber = $"B2026-{(i + 1):D3}",
                ExpiryDate = today.AddMonths(14 + i),
                InitialQuantity = qty,
                AvailableQuantity = qty,
                ReceivedDate = DateTime.UtcNow,
                IsActive = true
            };
            batches.Add(batch);
        }

        db.MedicineBatches.AddRange(batches);
        await db.SaveChangesAsync();

        foreach (var batch in batches)
        {
            transactions.Add(new InventoryTransaction
            {
                MedicineId = batch.MedicineId,
                BatchId = batch.BatchId,
                TransactionType = InventoryTransactionType.StockAdded,
                QuantityChange = batch.InitialQuantity,
                Notes = "Initial seeded inventory batch",
                CreatedAt = DateTime.UtcNow
            });
        }

        db.InventoryTransactions.AddRange(transactions);
        await db.SaveChangesAsync();
    }
}
