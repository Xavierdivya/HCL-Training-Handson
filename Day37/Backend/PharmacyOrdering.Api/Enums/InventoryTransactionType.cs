namespace PharmacyOrdering.Api.Enums;

public enum InventoryTransactionType
{
    StockAdded = 0,
    OrderDeducted = 1,
    OrderCancelledRestored = 2,
    ManualAdjustment = 3,
    ExpiredWriteOff = 4
}
