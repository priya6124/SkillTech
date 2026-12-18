public class CourseSkillMapping
{
    public int Id { get; set; }
    public int CourseDefinitionId { get; set; }
    public int SkillId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
