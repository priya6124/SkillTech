public class StudentPreference
{
    public int Id { get; set; }
    public int StudentProfileId { get; set; }
    public string PreferredLanguage { get; set; } = string.Empty;
    public string PreferredDeliveryMode { get; set; } = string.Empty;
    public int? PreferredTrainingCenterId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
