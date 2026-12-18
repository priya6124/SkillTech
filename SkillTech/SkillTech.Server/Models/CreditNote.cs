public class CreditNote
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public string CreditNoteNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
