public class SessionRoom
{
    public int Id { get; set; }
    public int TrainingSessionId { get; set; }
    public int TrainingRoomId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
