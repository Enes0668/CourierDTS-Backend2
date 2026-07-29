namespace CourierDTS.Models
{
    // Users - Admin ve Courier'in birleştiği tek sınıf. Role alanı hangi tür
    // kullanıcı olduğunu belirliyor; Sex/DateOfBirth/IsActive/LastLat/LastLng/
    // ActiveVehicleId sadece Role=Courier için anlamlı, Admin satırlarında
    // null/varsayılan kalıyor.
    public class User : BaseEntity
    {
        public UserRole Role { get; set; }

        // Username: giriş kimliği (login'de Password ile birlikte kontrol edilir).
        // FullName: kişinin görünen tam adı (ör. "Ahmet Yılmaz") - hem Admin hem
        // Courier için geçerli, ayrı Name/Surname alanlarına bölünmüyor.
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;

        // Courier'e özel alanlar - eski tblKuryeler PDF'inden harmanlandı,
        // Admin için kullanılmıyor (null).
        public char? Sex { get; set; }
        public DateOnly? DateOfBirth { get; set; }

        public string Phone { get; set; } = string.Empty;

        // İlkel giriş kontrolü için - düz metin değil, hash olarak saklanıyor.
        // Gerçek auth (Azure AD) gelince bu alan/login endpoint'leri kaldırılacak.
        public string PasswordHash { get; set; } = string.Empty;

        // İstihdam durumu değil - kuryenin şu an vardiyada/online olup olmadığı.
        // Courier'e özel, Admin satırlarında null (Admin için "aktif/pasif" diye
        // bir kavram yok - false yazmak "admin pasif" gibi yanlış bir anlam taşırdı).
        public bool? IsActive { get; set; }

        // Kuryenin son bilinen konumu - canlı haritada her kurye için
        // ayrı TelemetryLog sorgusu atmadan hızlıca gösterebilmek için.
        public double? LastLat { get; set; }
        public double? LastLng { get; set; }

        public int? ActiveVehicleId { get; set; }
        public Vehicle? ActiveVehicle { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
