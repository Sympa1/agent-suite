using System.ComponentModel.DataAnnotations;

namespace AgentSuite.ErpMock.Entities;

/// <summary>
/// Repräsentiert eine GoBD-konforme Ausgangsrechnung inklusive Mahnstufe (0-3) und Verknüpfung zu Auftrag/Lieferschein.
/// </summary>
public class Invoice
{
    public int Id { get; set; }

    [Required]
    [MaxLength(32)]
    public string InvoiceNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }

    public int? OrderId { get; set; }

    public int? DeliveryNoteId { get; set; }

    public DateTime InvoiceDate { get; set; }

    public DateTime DueDate { get; set; }

    public decimal TotalNet { get; set; }

    public decimal TotalGross { get; set; }

    public decimal PaidAmount { get; set; }

    /// <summary>
    /// Aktuelle Mahnstufe von 0 (keine Mahnung) bis 3 (letzte Mahnung / Inkasso-Vorstufe).
    /// </summary>
    [Range(0, 3)]
    public int DunningLevel { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Open;

    public Customer? Customer { get; set; }
    public Order? Order { get; set; }
    public DeliveryNote? DeliveryNote { get; set; }
    public ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    public CancellationInvoice? CancellationInvoice { get; set; }
    public ICollection<CreditNote> CreditNotes { get; set; } = new List<CreditNote>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

/// <summary>
/// Repräsentiert eine einzelne Rechnungsposition mit optionalem Bezug zur Lieferscheinposition.
/// </summary>
public class InvoiceItem
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }

    public int ProductId { get; set; }

    public int? DeliveryNoteItemId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TaxRate { get; set; }

    public decimal LineTotalNet { get; set; }

    public Invoice? Invoice { get; set; }
    public Product? Product { get; set; }
    public DeliveryNoteItem? DeliveryNoteItem { get; set; }
}

/// <summary>
/// Repräsentiert einen GoBD-konformen Stornobeleg (z. B. ST-RE-2026-001) zu einer fehlerhaften Ausgangsrechnung,
/// da gebuchte Rechnungen nach GoBD nicht gelöscht oder überschrieben werden dürfen.
/// </summary>
public class CancellationInvoice
{
    public int Id { get; set; }

    [Required]
    [MaxLength(32)]
    public string CancellationNumber { get; set; } = string.Empty;

    public int OriginalInvoiceId { get; set; }

    public DateTime CancellationDate { get; set; }

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public decimal TotalNet { get; set; }

    public decimal TotalGross { get; set; }

    public Invoice? OriginalInvoice { get; set; }
}

/// <summary>
/// Repräsentiert eine kaufmännische Gutschrift (z. B. GS-2026-001) für Retouren, Kulanz oder Preisminderungen.
/// </summary>
public class CreditNote
{
    public int Id { get; set; }

    [Required]
    [MaxLength(32)]
    public string CreditNoteNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }

    public int? OriginalInvoiceId { get; set; }

    public int? DeliveryNoteId { get; set; }

    public DateTime CreditDate { get; set; }

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public decimal TotalNet { get; set; }

    public decimal TotalGross { get; set; }

    public CreditNoteStatus Status { get; set; } = CreditNoteStatus.Draft;

    public Customer? Customer { get; set; }
    public Invoice? OriginalInvoice { get; set; }
    public DeliveryNote? DeliveryNote { get; set; }
    public ICollection<CreditNoteItem> Items { get; set; } = new List<CreditNoteItem>();
    public CancellationCreditNote? CancellationCreditNote { get; set; }
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

/// <summary>
/// Repräsentiert eine Gutschriftsposition inklusive Steuerung, ob retournierte Ware wieder eingelagert wird.
/// </summary>
public class CreditNoteItem
{
    public int Id { get; set; }

    public int CreditNoteId { get; set; }

    public int? ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TaxRate { get; set; }

    public decimal LineTotalNet { get; set; }

    public bool RestockReturnedGoods { get; set; }

    public CreditNote? CreditNote { get; set; }
    public Product? Product { get; set; }
}

/// <summary>
/// Repräsentiert eine GoBD-konforme Stornogutschrift (z. B. ST-GS-2026-001) zur Rückabwicklung einer bereits ausgestellten Gutschrift.
/// </summary>
public class CancellationCreditNote
{
    public int Id { get; set; }

    [Required]
    [MaxLength(32)]
    public string CancellationCreditNoteNumber { get; set; } = string.Empty;

    public int OriginalCreditNoteId { get; set; }

    public DateTime CancellationDate { get; set; }

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public decimal TotalNet { get; set; }

    public decimal TotalGross { get; set; }

    public CreditNote? OriginalCreditNote { get; set; }
}
