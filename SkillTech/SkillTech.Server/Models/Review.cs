public class Review
{
    public int Id { get; set; }
    public int StudentProfileId { get; set; }
    public int CourseDefinitionId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
