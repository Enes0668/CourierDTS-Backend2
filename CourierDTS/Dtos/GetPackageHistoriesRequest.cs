namespace CourierDTS.Dtos
{
    // POST /api/packagehistories - eskiden GET ?packageId=&page=&pageSize= idi;
    // packageId (chain-of-custody geçmişine erişen bir kimlik) URL'de/access
    // log'larda düz metin olarak kalmasın diye body'ye taşındı.
    public class GetPackageHistoriesRequest
    {
        public int? PackageId { get; set; }
        public int? Page { get; set; }
        public int? PageSize { get; set; }
    }
}
