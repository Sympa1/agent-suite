using System.ComponentModel.DataAnnotations;

namespace AgentSuite.ErpMock.Entities;

/// <summary>
/// Repräsentiert einen Zahlungsvorgang (Überweisung, SEPA-Lastschrift oder Gutschriftsverrechnung).
/// </summary>
public class Payment
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public int? InvoiceId { get; set; }

    public int? CreditNoteId { get; set; }

    public DateTime PaymentDate { get; set; }

    public decimal Amount { get; set; }

    public PaymentMethod PaymentMethod { get; set; }

    public Customer? Customer { get; set; }
    public Invoice? Invoice { get; set; }
    public CreditNote? CreditNote { get; set; }
}

/// <summary>
/// Repräsentiert eine CRM-Freitextnotiz zu einem Kunden.
/// Hinweis für Security-Harness: Da Freitexte aus externen E-Mails oder Notizen stammen können,
/// gelten diese Inhalte als untrusted und dienen auch zur Evaluation von Indirect Prompt Injections.
/// </summary>
public class CustomerNote
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    [MaxLength(150)]
    public string Author { get; set; } = string.Empty;

    public CustomerNoteCategory Category { get; set; }

    [Required]
    [MaxLength(4000)]
    public string NoteText { get; set; } = string.Empty;

    public Customer? Customer { get; set; }
}
