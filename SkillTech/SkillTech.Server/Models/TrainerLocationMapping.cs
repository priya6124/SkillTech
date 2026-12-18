public class TrainerLocationMapping
{
    public int Id { get; set; }
    public int TrainerProfileId { get; set; }
    public int TrainingCenterId { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
