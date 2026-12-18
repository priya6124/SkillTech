public class CenterOperatingHours
{
    public int Id { get; set; }
    public int TrainingCenterId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan OpensAt { get; set; }
    public TimeSpan ClosesAt { get; set; }
    public bool IsClosed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
