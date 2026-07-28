namespace CourierDTS.Dtos
{
    // PUT /api/packages/bulk-assign
    public class BulkAssignCourierRequest
    {
        public List<int> PackageIds { get; set; } = new();

        // null gönderilirse paketler havuza geri döner (atama kaldırılır).
        public int? CourierId { get; set; }
    }
}
