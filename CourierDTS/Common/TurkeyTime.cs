namespace CourierDTS.Common
{
    // Türkiye 2016'dan beri yaz saati uygulamıyor, sabit UTC+3 - bu yüzden
    // TimeZoneInfo.FindSystemTimeZoneById yerine sabit offset kullanılıyor
    // (Windows'ta "Turkey Standard Time", Linux'ta "Europe/Istanbul" id'leri
    // farklı olduğundan platformlar arası kırılma riskini de ortadan kaldırıyor).
    // Kind=Utc olarak damgalanıyor çünkü Npgsql "timestamptz" kolonlarına sadece
    // Kind=Utc bir DateTime yazılmasına izin veriyor; saat değeri Türkiye saati,
    // Kind etiketi sadece Npgsql'i tatmin etmek için Utc.
    public static class TurkeyTime
    {
        public static DateTime Now => DateTime.SpecifyKind(DateTime.UtcNow.AddHours(3), DateTimeKind.Utc);
    }
}
