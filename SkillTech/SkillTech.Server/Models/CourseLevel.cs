public class CourseLevel
{
    public int Id { get; set; }
    public int CourseDefinitionId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int LevelOrder { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
