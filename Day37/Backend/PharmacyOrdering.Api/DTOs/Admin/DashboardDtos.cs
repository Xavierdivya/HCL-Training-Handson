namespace PharmacyOrdering.Api.DTOs.Admin;

public class AdminDashboardStatsDto
{
    public int TotalCustomers { get; set; }
    public int TotalPharmacists { get; set; }
    public int TotalMedicines { get; set; }
    public int TotalCategories { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int CompletedOrders { get; set; }
    public int TotalPrescriptions { get; set; }
    public int LowStockMedicinesCount { get; set; }
    public int ExpiredBatchesCount { get; set; }
    public int NearExpiryBatchesCount { get; set; }
}

public class PharmacistDashboardStatsDto
{
    public int TotalPrescriptions { get; set; }
    public int PendingPrescriptions { get; set; }
    public int UnderReviewPrescriptions { get; set; }
    public int ApprovedPrescriptions { get; set; }
    public int RejectedPrescriptions { get; set; }
    public int RequiresCorrectionPrescriptions { get; set; }
    public int OrdersAwaitingReview { get; set; }
}
