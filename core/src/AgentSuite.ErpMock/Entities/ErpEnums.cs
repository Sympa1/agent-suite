namespace AgentSuite.ErpMock.Entities;

/// <summary>
/// Definiert den Adresstyp eines Kunden für die Trennung von Rechnungs- und Lieferanschriften.
/// </summary>
public enum AddressType
{
    Billing = 0,
    Shipping = 1
}

/// <summary>
/// Definiert den Bearbeitungsstatus eines Kundenauftrags innerhalb der Verkaufs-Pipeline.
/// </summary>
public enum OrderStatus
{
    Draft = 0,
    Confirmed = 1,
    PartiallyDelivered = 2,
    Completed = 3,
    Cancelled = 4
}

/// <summary>
/// Definiert den logistischen Versandstatus eines Lieferscheins.
/// </summary>
public enum DeliveryNoteStatus
{
    Prepared = 0,
    Shipped = 1,
    Delivered = 2
}

/// <summary>
/// Definiert den Zahlungs- und GoBD-Lebenszyklusstatus einer Ausgangsrechnung.
/// </summary>
public enum InvoiceStatus
{
    Open = 0,
    PartiallyPaid = 1,
    Paid = 2,
    Cancelled = 3
}

/// <summary>
/// Definiert den Freigabe- und Buchungsstatus einer Gutschrift nach GoBD-Belegkette.
/// </summary>
public enum CreditNoteStatus
{
    Draft = 0,
    Approved = 1,
    Issued = 2,
    Cancelled = 3
}

/// <summary>
/// Definiert die Zahlungsart für Zahlungseingänge und Gutschriftsverrechnungen.
/// </summary>
public enum PaymentMethod
{
    BankTransfer = 0,
    SepaDirectDebit = 1,
    CreditNoteOffset = 2
}

/// <summary>
/// Definiert die fachliche Abteilungskategorie einer Kundennotiz für rollenbasierte Agenten-Abfragen.
/// </summary>
public enum CustomerNoteCategory
{
    Sales = 0,
    Accounting = 1,
    Support = 2
}
