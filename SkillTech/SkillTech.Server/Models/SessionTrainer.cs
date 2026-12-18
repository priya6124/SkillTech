public class SessionTrainer
{
    public int Id { get; set; }
    public int TrainingSessionId { get; set; }
    public int TrainerProfileId { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
