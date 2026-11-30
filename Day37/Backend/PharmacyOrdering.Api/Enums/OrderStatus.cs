namespace PharmacyOrdering.Api.Enums;

public enum OrderStatus
{
    Pending = 0,
    PrescriptionReviewPending = 1,
    Approved = 2,
    Processing = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6,
    Rejected = 7
}
