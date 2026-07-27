namespace CourierDTS.Models
{
    // Users.Role - Admin ve Courier artık tek bir Users tablosunda/User sınıfında
    // tutuluyor, bu alan ikisini birbirinden ayırıyor.
    public enum UserRole
    {
        Admin,
        Courier
    }

    // Journeys.Status
    public enum JourneyStatus
    {
        InProgress,
        Completed,
        Cancelled
    }

    // Packages.Status - sequence diyagramındaki "201 Created (Status: Pending)" ile başlıyor.
    public enum PackageStatus
    {
        Pending,
        PickedUp,
        InTransit,
        Delivered,
        Cancelled
    }

    // PackageHistories.ActionType - /api/packages/sync-actions içindeki actionType değerleri.
    public enum PackageActionType
    {
        PickedUp,
        InTransit,
        Delivered,
        Cancelled
    }
}
