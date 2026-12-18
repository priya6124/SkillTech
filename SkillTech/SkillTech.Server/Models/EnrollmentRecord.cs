public class EnrollmentRecord
{
    public int Id { get; set; }
    public int StudentProfileId { get; set; }
    public int CourseCohortId { get; set; }
    public int? BookingItemId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
