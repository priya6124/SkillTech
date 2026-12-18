public class ReservationHold
{
    public int Id { get; set; }
    public int CourseCohortId { get; set; }
    public int UserId { get; set; }
    public int Seats { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
