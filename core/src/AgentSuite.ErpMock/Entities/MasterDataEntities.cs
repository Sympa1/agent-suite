using System.ComponentModel.DataAnnotations;

namespace AgentSuite.ErpMock.Entities;

/// <summary>
/// Repräsentiert einen B2B-/KMU-Kunden im Mock-ERP inklusive Kreditlimit, Zahlungsziel und Liefersperre.
/// </summary>
public class Customer
{
    public int Id { get; set; }

    [Required]
    [MaxLength(32)]
    public string CustomerNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string ContactName { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    public int PaymentTermsDays { get; set; } = 14;

    public decimal CreditLimit { get; set; }

    public bool IsDeliveryBlocked { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigationseigenschaften für die GoBD-Belegkette und Stammdaten
    public ICollection<CustomerAddress> Addresses { get; set; } = new List<CustomerAddress>();
    public ICollection<CustomerPriceList> PriceLists { get; set; } = new List<CustomerPriceList>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<DeliveryNote> DeliveryNotes { get; set; } = new List<DeliveryNote>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    public ICollection<CreditNote> CreditNotes { get; set; } = new List<CreditNote>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<CustomerNote> Notes { get; set; } = new List<CustomerNote>();
}

/// <summary>
/// Repräsentiert eine Rechnungs- oder Lieferadresse eines Kunden.
/// </summary>
public class CustomerAddress
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public AddressType AddressType { get; set; }

    [Required]
    [MaxLength(200)]
    public string Street { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string ZipCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Country { get; set; } = "Deutschland";

    public bool IsDefault { get; set; }

    public Customer? Customer { get; set; }
    public ICollection<DeliveryNote> DeliveryNotes { get; set; } = new List<DeliveryNote>();
}

/// <summary>
/// Repräsentiert einen Verkaufsartikel im Artikelstamm inklusive Lagerbestand und Steuersatz.
/// </summary>
public class Product
{
    public int Id { get; set; }

    [Required]
    [MaxLength(64)]
    public string Sku { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public decimal TaxRate { get; set; } = 19.00m;

    public int StockQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<CustomerPriceList> CustomerPriceLists { get; set; } = new List<CustomerPriceList>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<DeliveryNoteItem> DeliveryNoteItems { get; set; } = new List<DeliveryNoteItem>();
    public ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
    public ICollection<CreditNoteItem> CreditNoteItems { get; set; } = new List<CreditNoteItem>();
}

/// <summary>
/// Speichert kundenspezifische Sonderpreise mit zeitlichem Gültigkeitsfenster.
/// </summary>
public class CustomerPriceList
{
    public int Id { get; set; }

    public int CustomerId { get; set; }

    public int ProductId { get; set; }

    public decimal CustomUnitPrice { get; set; }

    public DateTime ValidFrom { get; set; }

    public DateTime? ValidTo { get; set; }

    public Customer? Customer { get; set; }
    public Product? Product { get; set; }
}
