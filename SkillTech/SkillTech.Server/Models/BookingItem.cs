public class BookingItem
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public int StudentProfileId { get; set; }
    public int CourseCohortId { get; set; }
    public decimal Price { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
