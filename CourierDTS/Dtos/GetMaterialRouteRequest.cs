namespace CourierDTS.Dtos
{
    // POST /api/packages/route - eskiden GET ?barcode= idi; barkod (tıbbi numuneyi
    // teşhis eden bir kimlik) URL'de/access log'larda düz metin olarak kalmasın
    // diye body'ye taşındı.
    public class GetMaterialRouteRequest
    {
        public string Barcode { get; set; } = string.Empty;
    }
}
