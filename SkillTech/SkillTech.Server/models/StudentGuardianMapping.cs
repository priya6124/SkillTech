public class StudentGuardianMapping
{
    public int Id { get; set; }
    public int StudentProfileId { get; set; }
    public int GuardianId { get; set; }
    public string Relationship { get; set; } = string.Empty;
    public bool IsPrimaryContact { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
