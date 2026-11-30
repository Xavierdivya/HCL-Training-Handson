using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmacyOrdering.Api.Data;
using PharmacyOrdering.Api.DTOs.Admin;
using PharmacyOrdering.Api.Enums;
using PharmacyOrdering.Api.Models;
using PharmacyOrdering.Api.Repositories.Interfaces;

namespace PharmacyOrdering.Api.Repositories.Implementations;

public class DashboardRepository : IDashboardRepository
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardRepository(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<AdminDashboardStatsDto> GetAdminStatsAsync(DateOnly today, DateOnly nearExpiryCutoff)
    {
        var customers = await _userManager.GetUsersInRoleAsync("Customer");
        var pharmacists = await _userManager.GetUsersInRoleAsync("Pharmacist");

        var totalMedicines = await _db.Medicines.CountAsync(m => m.IsActive);
        var totalCategories = await _db.MedicineCategories.CountAsync(c => c.IsActive);
        var totalOrders = await _db.Orders.CountAsync();
        var pendingOrders = await _db.Orders.CountAsync(o =>
            o.OrderStatus == OrderStatus.Pending ||
            o.OrderStatus == OrderStatus.PrescriptionReviewPending ||
            o.OrderStatus == OrderStatus.Approved ||
            o.OrderStatus == OrderStatus.Processing);
        var completedOrders = await _db.Orders.CountAsync(o => o.OrderStatus == OrderStatus.Delivered);
        var totalPrescriptions = await _db.Prescriptions.CountAsync();

        var activeMedicines = await _db.Medicines
            .Include(m => m.Batches)
            .Where(m => m.IsActive)
            .ToListAsync();

        var lowStockCount = activeMedicines.Count(m =>
        {
            var available = m.Batches
                .Where(b => b.IsActive && b.AvailableQuantity > 0 && b.ExpiryDate > today)
                .Sum(b => b.AvailableQuantity);
            return available <= m.LowStockThreshold;
        });

        var expiredBatchesCount = await _db.MedicineBatches
            .CountAsync(b => b.IsActive && b.AvailableQuantity > 0 && b.ExpiryDate <= today);

        var nearExpiryBatchesCount = await _db.MedicineBatches
            .CountAsync(b => b.IsActive && b.AvailableQuantity > 0 && b.ExpiryDate > today && b.ExpiryDate <= nearExpiryCutoff);

        return new AdminDashboardStatsDto
        {
            TotalCustomers = customers.Count,
            TotalPharmacists = pharmacists.Count,
            TotalMedicines = totalMedicines,
            TotalCategories = totalCategories,
            TotalOrders = totalOrders,
            PendingOrders = pendingOrders,
            CompletedOrders = completedOrders,
            TotalPrescriptions = totalPrescriptions,
            LowStockMedicinesCount = lowStockCount,
            ExpiredBatchesCount = expiredBatchesCount,
            NearExpiryBatchesCount = nearExpiryBatchesCount
        };
    }

    public async Task<PharmacistDashboardStatsDto> GetPharmacistStatsAsync()
    {
        return new PharmacistDashboardStatsDto
        {
            TotalPrescriptions = await _db.Prescriptions.CountAsync(),
            PendingPrescriptions = await _db.Prescriptions.CountAsync(p => p.Status == PrescriptionStatus.Pending),
            UnderReviewPrescriptions = await _db.Prescriptions.CountAsync(p => p.Status == PrescriptionStatus.UnderReview),
            ApprovedPrescriptions = await _db.Prescriptions.CountAsync(p => p.Status == PrescriptionStatus.Approved),
            RejectedPrescriptions = await _db.Prescriptions.CountAsync(p => p.Status == PrescriptionStatus.Rejected),
            RequiresCorrectionPrescriptions = await _db.Prescriptions.CountAsync(p => p.Status == PrescriptionStatus.RequiresCorrection),
            OrdersAwaitingReview = await _db.Orders.CountAsync(o => o.OrderStatus == OrderStatus.PrescriptionReviewPending)
        };
    }
}
