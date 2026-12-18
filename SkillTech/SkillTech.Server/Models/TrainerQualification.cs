public class TrainerQualification
{
    public int Id { get; set; }
    public int TrainerProfileId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string IssuingBody { get; set; } = string.Empty;
    public DateTime? IssuedOn { get; set; }
    public DateTime? ExpiresOn { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
