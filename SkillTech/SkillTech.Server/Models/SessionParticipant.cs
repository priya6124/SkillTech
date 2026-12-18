public class SessionParticipant
{
    public int Id { get; set; }
    public int TrainingSessionId { get; set; }
    public int StudentProfileId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
