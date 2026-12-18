public class RoomEquipment
{
    public int Id { get; set; }
    public int TrainingRoomId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
