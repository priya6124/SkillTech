public class TrainerSkillMapping
{
    public int Id { get; set; }
    public int TrainerProfileId { get; set; }
    public int SkillId { get; set; }
    public string ProficiencyLevel { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
