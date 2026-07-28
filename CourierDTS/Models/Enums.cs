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
    // Damaged/Lost SONA eklendi (Pending=0...Cancelled=4 sabit kalmalı) - Status
    // veritabanında INTEGER olarak saklanıyor, araya eklemek var olan satırların
    // anlamını bozar.
    public enum PackageStatus
    {
        Pending,
        PickedUp,
        InTransit,
        Delivered,
        Cancelled,
        Damaged,
        Lost
    }

    // PackageHistories.ActionType - /api/packages/sync-actions içindeki actionType değerleri.
    // Damaged/Lost SONA eklendi, aynı sebeple (bkz. PackageStatus).
    public enum PackageActionType
    {
        PickedUp,
        InTransit,
        Delivered,
        Cancelled,
        Damaged,
        Lost
    }
}
