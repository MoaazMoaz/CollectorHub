namespace CollectorHub.Models
{
    public class Photo
    {
        public int Id { get; set; }
        public int ItemId { get; set; }
        public string ItemName { get; set; } = "";
        public string FilePath { get; set; } = "";
        public bool IsMain { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}