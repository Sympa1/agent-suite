using System.ComponentModel.DataAnnotations;

namespace AgentSuite.ErpMock.Entities;

/// <summary>
/// Repräsentiert einen Kundenauftrag als Ausgangspunkt der verkaufsseitigen Belegkette.
/// </summary>
public class Order
{
    public int Id { get; set; }

    [Required]
    [MaxLength(32)]
    public string OrderNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }

    public DateTime OrderDate { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Draft;

    public decimal TotalNet { get; set; }

    public decimal TotalGross { get; set; }

    public Customer? Customer { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<DeliveryNote> DeliveryNotes { get; set; } = new List<DeliveryNote>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

/// <summary>
/// Repräsentiert eine einzelne Auftragsposition mit historisiertem Einzelpreis und Steuersatz.
/// </summary>
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal TaxRate { get; set; }

    public decimal LineTotalNet { get; set; }

    public Order? Order { get; set; }
    public Product? Product { get; set; }
    public ICollection<DeliveryNoteItem> DeliveryNoteItems { get; set; } = new List<DeliveryNoteItem>();
}

/// <summary>
/// Repräsentiert einen Lieferschein (Teil- oder Komplettlieferung zu einem Auftrag).
/// </summary>
public class DeliveryNote
{
    public int Id { get; set; }

    [Required]
    [MaxLength(32)]
    public string DeliveryNoteNumber { get; set; } = string.Empty;

    public int OrderId { get; set; }

    public int CustomerId { get; set; }

    public int ShippingAddressId { get; set; }

    public DateTime DeliveryDate { get; set; }

    [MaxLength(100)]
    public string TrackingNumber { get; set; } = string.Empty;

    public DeliveryNoteStatus Status { get; set; } = DeliveryNoteStatus.Prepared;

    public Order? Order { get; set; }
    public Customer? Customer { get; set; }
    public CustomerAddress? ShippingAddress { get; set; }
    public ICollection<DeliveryNoteItem> Items { get; set; } = new List<DeliveryNoteItem>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    public ICollection<CreditNote> CreditNotes { get; set; } = new List<CreditNote>();
}

/// <summary>
/// Repräsentiert eine gelieferte Position auf einem Lieferschein mit Bezug zur ursprünglichen Auftragsposition.
/// </summary>
public class DeliveryNoteItem
{
    public int Id { get; set; }

    public int DeliveryNoteId { get; set; }

    public int OrderItemId { get; set; }

    public int ProductId { get; set; }

    public int DeliveredQuantity { get; set; }

    public DeliveryNote? DeliveryNote { get; set; }
    public OrderItem? OrderItem { get; set; }
    public Product? Product { get; set; }
    public ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
}
