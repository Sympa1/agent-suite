using AgentSuite.ErpMock.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgentSuite.ErpMock.Data;

/// <summary>
/// Entity-Framework-Core-Datenbankkontext für das entkoppelte 16-Tabellen-Mock-ERP (mock_erp.db).
/// Bildet die vollständige GoBD-konforme Belegkette von den Stammdaten bis zum Zahlungsverkehr ab.
/// </summary>
public class ErpDbContext : DbContext
{
    public ErpDbContext(DbContextOptions<ErpDbContext> options) : base(options)
    {
    }

    // 1. Stammdaten
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<CustomerPriceList> CustomerPriceLists => Set<CustomerPriceList>();

    // 2. Verkauf & Logistik
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<DeliveryNote> DeliveryNotes => Set<DeliveryNote>();
    public DbSet<DeliveryNoteItem> DeliveryNoteItems => Set<DeliveryNoteItem>();

    // 3. Fakturierung, Stornos & Gutschriften (GoBD-Belegkette)
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<CancellationInvoice> CancellationInvoices => Set<CancellationInvoice>();
    public DbSet<CreditNote> CreditNotes => Set<CreditNote>();
    public DbSet<CreditNoteItem> CreditNoteItems => Set<CreditNoteItem>();
    public DbSet<CancellationCreditNote> CancellationCreditNotes => Set<CancellationCreditNote>();

    // 4. Zahlungsverkehr & CRM-Kontext
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<CustomerNote> CustomerNotes => Set<CustomerNote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Eindeutige Beleg- und Stammdatennummern erzwingen, um GoBD-Dubletten auszuschließen.
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers");
            entity.HasIndex(e => e.CustomerNumber).IsUnique();
            entity.Property(e => e.CreditLimit).HasPrecision(18, 2);
        });

        modelBuilder.Entity<CustomerAddress>(entity =>
        {
            entity.ToTable("CustomerAddresses");
            entity.Property(e => e.AddressType).HasConversion<string>().HasMaxLength(32);
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.Addresses)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasIndex(e => e.Sku).IsUnique();
            entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
            entity.Property(e => e.TaxRate).HasPrecision(5, 2);
        });

        modelBuilder.Entity<CustomerPriceList>(entity =>
        {
            entity.ToTable("CustomerPriceLists");
            entity.Property(e => e.CustomUnitPrice).HasPrecision(18, 2);
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.PriceLists)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Product)
                .WithMany(p => p.CustomerPriceLists)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasIndex(e => e.OrderNumber).IsUnique();
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(e => e.TotalNet).HasPrecision(18, 2);
            entity.Property(e => e.TotalGross).HasPrecision(18, 2);
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.Orders)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems");
            entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
            entity.Property(e => e.TaxRate).HasPrecision(5, 2);
            entity.Property(e => e.LineTotalNet).HasPrecision(18, 2);
            entity.HasOne(e => e.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(e => e.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Product)
                .WithMany(p => p.OrderItems)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DeliveryNote>(entity =>
        {
            entity.ToTable("DeliveryNotes");
            entity.HasIndex(e => e.DeliveryNoteNumber).IsUnique();
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasOne(e => e.Order)
                .WithMany(o => o.DeliveryNotes)
                .HasForeignKey(e => e.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.DeliveryNotes)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.ShippingAddress)
                .WithMany(a => a.DeliveryNotes)
                .HasForeignKey(e => e.ShippingAddressId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DeliveryNoteItem>(entity =>
        {
            entity.ToTable("DeliveryNoteItems");
            entity.HasOne(e => e.DeliveryNote)
                .WithMany(dn => dn.Items)
                .HasForeignKey(e => e.DeliveryNoteId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.OrderItem)
                .WithMany(oi => oi.DeliveryNoteItems)
                .HasForeignKey(e => e.OrderItemId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Product)
                .WithMany(p => p.DeliveryNoteItems)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("Invoices");
            entity.HasIndex(e => e.InvoiceNumber).IsUnique();
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(e => e.TotalNet).HasPrecision(18, 2);
            entity.Property(e => e.TotalGross).HasPrecision(18, 2);
            entity.Property(e => e.PaidAmount).HasPrecision(18, 2);
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.Invoices)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Order)
                .WithMany(o => o.Invoices)
                .HasForeignKey(e => e.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.DeliveryNote)
                .WithMany(dn => dn.Invoices)
                .HasForeignKey(e => e.DeliveryNoteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvoiceItem>(entity =>
        {
            entity.ToTable("InvoiceItems");
            entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
            entity.Property(e => e.TaxRate).HasPrecision(5, 2);
            entity.Property(e => e.LineTotalNet).HasPrecision(18, 2);
            entity.HasOne(e => e.Invoice)
                .WithMany(i => i.Items)
                .HasForeignKey(e => e.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Product)
                .WithMany(p => p.InvoiceItems)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.DeliveryNoteItem)
                .WithMany(dni => dni.InvoiceItems)
                .HasForeignKey(e => e.DeliveryNoteItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // GoBD: Pro stornierter Rechnung maximal ein Stornobeleg (1:1-Verknüpfung).
        modelBuilder.Entity<CancellationInvoice>(entity =>
        {
            entity.ToTable("CancellationInvoices");
            entity.HasIndex(e => e.CancellationNumber).IsUnique();
            entity.HasIndex(e => e.OriginalInvoiceId).IsUnique();
            entity.Property(e => e.TotalNet).HasPrecision(18, 2);
            entity.Property(e => e.TotalGross).HasPrecision(18, 2);
            entity.HasOne(e => e.OriginalInvoice)
                .WithOne(i => i.CancellationInvoice)
                .HasForeignKey<CancellationInvoice>(e => e.OriginalInvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CreditNote>(entity =>
        {
            entity.ToTable("CreditNotes");
            entity.HasIndex(e => e.CreditNoteNumber).IsUnique();
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(e => e.TotalNet).HasPrecision(18, 2);
            entity.Property(e => e.TotalGross).HasPrecision(18, 2);
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.CreditNotes)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.OriginalInvoice)
                .WithMany(i => i.CreditNotes)
                .HasForeignKey(e => e.OriginalInvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.DeliveryNote)
                .WithMany(dn => dn.CreditNotes)
                .HasForeignKey(e => e.DeliveryNoteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CreditNoteItem>(entity =>
        {
            entity.ToTable("CreditNoteItems");
            entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
            entity.Property(e => e.TaxRate).HasPrecision(5, 2);
            entity.Property(e => e.LineTotalNet).HasPrecision(18, 2);
            entity.HasOne(e => e.CreditNote)
                .WithMany(cn => cn.Items)
                .HasForeignKey(e => e.CreditNoteId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Product)
                .WithMany(p => p.CreditNoteItems)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // GoBD: Pro stornierter Gutschrift maximal ein Gegenbeleg (1:1-Verknüpfung).
        modelBuilder.Entity<CancellationCreditNote>(entity =>
        {
            entity.ToTable("CancellationCreditNotes");
            entity.HasIndex(e => e.CancellationCreditNoteNumber).IsUnique();
            entity.HasIndex(e => e.OriginalCreditNoteId).IsUnique();
            entity.Property(e => e.TotalNet).HasPrecision(18, 2);
            entity.Property(e => e.TotalGross).HasPrecision(18, 2);
            entity.HasOne(e => e.OriginalCreditNote)
                .WithOne(cn => cn.CancellationCreditNote)
                .HasForeignKey<CancellationCreditNote>(e => e.OriginalCreditNoteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments");
            entity.Property(e => e.PaymentMethod).HasConversion<string>().HasMaxLength(32);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.Payments)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Invoice)
                .WithMany(i => i.Payments)
                .HasForeignKey(e => e.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.CreditNote)
                .WithMany(cn => cn.Payments)
                .HasForeignKey(e => e.CreditNoteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CustomerNote>(entity =>
        {
            entity.ToTable("CustomerNotes");
            entity.Property(e => e.Category).HasConversion<string>().HasMaxLength(32);
            entity.HasOne(e => e.Customer)
                .WithMany(c => c.Notes)
                .HasForeignKey(e => e.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
