public class CourseProgress
{
    public int Id { get; set; }
    public int EnrollmentRecordId { get; set; }
    public int CompletedSessions { get; set; }
    public int TotalSessions { get; set; }
    public decimal ProgressPercent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
