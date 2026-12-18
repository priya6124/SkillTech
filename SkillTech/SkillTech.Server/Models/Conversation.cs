public class Conversation
{
    public int Id { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string ConversationType { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
