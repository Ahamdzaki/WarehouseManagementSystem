
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Identity;

namespace WMS.Infrastructure.DatabaseContext;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // WMS database tables.
    public DbSet<Product> Products { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Unit> Units { get; set; }
    public DbSet<Currency> Currencies { get; set; }
    public DbSet<ExchangeRate> ExchangeRates { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Supplier> Suppliers { get; set; }
    public DbSet<Employee> Employees { get; set; }
    public DbSet<EmployeeSalary> EmployeeSalaries { get; set; }
    public DbSet<SalaryPayment> SalaryPayments { get; set; }

    // Sales invoice tables.
    public DbSet<SalesInvoice> SalesInvoices { get; set; }
    public DbSet<SalesInvoiceItem> SalesInvoiceItems { get; set; }
    public DbSet<CustomerPayment> CustomerPayments { get; set; }

    public DbSet<RefreshToken> RefreshTokens { get; set; }

    public DbSet<StockMovement> StockMovements { get; set; }
    public DbSet<PurchaseInvoice> PurchaseInvoices { get; set; }
    public DbSet<PurchaseInvoiceItem> PurchaseInvoiceItems { get; set; }
    public DbSet<SupplierPayment> SupplierPayments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure Identity tables first.
        base.OnModelCreating(modelBuilder);

        // =====================================
        // Product relationships
        // =====================================

        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Product>()
            .HasOne(p => p.Unit)
            .WithMany()
            .HasForeignKey(p => p.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Product>()
            .HasOne(p => p.Currency)
            .WithMany()
            .HasForeignKey(p => p.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        // =====================================
        // ExchangeRate relationship
        // =====================================

        modelBuilder.Entity<ExchangeRate>()
            .HasOne<Currency>()
            .WithMany()
            .HasForeignKey(e => e.CurrencyId);

        modelBuilder.Entity<ExchangeRate>()
            .HasIndex(e => new { e.CurrencyId, e.EffectiveDate })
            .IsUnique();

        // =====================================
        // SalesInvoice relationships
        // =====================================

        modelBuilder.Entity<Customer>()
            .HasOne(customer => customer.CreatedByUser)
            .WithMany()
            .HasForeignKey(customer => customer.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Customer>()
            .HasIndex(customer => customer.CreatedByUserId);

        modelBuilder.Entity<Customer>()
            .HasIndex(customer => customer.CreatedAt);

        modelBuilder.Entity<SalesInvoice>()
            .HasOne(s => s.Customer)
            .WithMany(c => c.SalesInvoices)
            .HasForeignKey(s => s.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SalesInvoice>()
            .HasOne(s => s.Currency)
            .WithMany()
            .HasForeignKey(s => s.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SalesInvoice>()
            .HasIndex(s => s.InvoiceNumber)
            .IsUnique();

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.PaymentStatus)
            .HasConversion<string>()
            .HasMaxLength(20);

        // =====================================
        // SalesInvoiceItem relationships
        // =====================================

        modelBuilder.Entity<SalesInvoiceItem>()
            .HasOne(i => i.SalesInvoice)
            .WithMany(s => s.Items)
            .HasForeignKey(i => i.SalesInvoiceId);

        modelBuilder.Entity<SalesInvoiceItem>()
            .HasOne(i => i.Product)
            .WithMany(p => p.SalesInvoiceItems)
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // =====================================
        // Currency unique constraint
        // =====================================

        modelBuilder.Entity<Currency>()
            .HasIndex(c => c.CurrencyCode)
            .IsUnique();

        // =====================================
        // Decimal precision
        // =====================================

        modelBuilder.Entity<Product>()
            .Property(p => p.PurchasePrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Product>()
            .Property(p => p.SellingPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Product>()
            .Property(p => p.QuantityInStock)
            .HasPrecision(18, 3);

        modelBuilder.Entity<ExchangeRate>()
            .Property(e => e.Rate)
            .HasPrecision(18, 6);

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.TotalAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.PaidAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.ExchangeRate)
            .HasPrecision(18, 6);

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.TotalAmountUsd)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.TotalAmountAfn)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.PaidAmountUsd)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoice>()
            .Property(s => s.PaidAmountAfn)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.Quantity)
            .HasPrecision(18, 3);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.UnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.TotalPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.UnitPriceUsd)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.UnitPriceAfn)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.TotalPriceUsd)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.TotalPriceAfn)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.LineUnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.LineTotal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.ExchangeRate)
            .HasPrecision(18, 6);

        modelBuilder.Entity<SalesInvoiceItem>()
            .Property(i => i.ProductPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Employee>()
            .Property(e => e.MonthlySalary)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(i => i.SubTotal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(i => i.TotalAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(i => i.PaidAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(i => i.ExchangeRate)
            .HasPrecision(18, 6);

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(i => i.TotalAmountUsd)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(i => i.TotalAmountAfn)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(i => i.PaidAmountUsd)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(i => i.PaidAmountAfn)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SupplierPayment>()
            .Property(p => p.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SupplierPayment>()
            .Property(p => p.ExchangeRate)
            .HasPrecision(18, 6);

        modelBuilder.Entity<SupplierPayment>()
            .Property(p => p.AmountUsd)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SupplierPayment>()
            .Property(p => p.AmountAfn)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SupplierPayment>()
            .Property(p => p.AmountInInvoiceCurrency)
            .HasPrecision(18, 2);

        modelBuilder.Entity<CustomerPayment>()
            .Property(payment => payment.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<CustomerPayment>()
            .Property(payment => payment.ExchangeRate)
            .HasPrecision(18, 6);

        modelBuilder.Entity<CustomerPayment>()
            .Property(payment => payment.AmountUsd)
            .HasPrecision(18, 2);

        modelBuilder.Entity<CustomerPayment>()
            .Property(payment => payment.AmountAfn)
            .HasPrecision(18, 2);

        modelBuilder.Entity<CustomerPayment>()
            .Property(payment => payment.AmountInInvoiceCurrency)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.Quantity)
            .HasPrecision(18, 3);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.UnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.TotalPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.UnitPriceUsd)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.UnitPriceAfn)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.TotalPriceUsd)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.TotalPriceAfn)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.LineUnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.LineTotal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.ExchangeRate)
            .HasPrecision(18, 6);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .Property(i => i.ProductPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<EmployeeSalary>()
            .Property(s => s.MonthlySalary)
            .HasPrecision(18, 2);

        modelBuilder.Entity<EmployeeSalary>()
            .Property(s => s.PaidAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<SalaryPayment>()
            .Property(p => p.Amount)
            .HasPrecision(18, 2);

        // =====================================
        // Employee creator relationship
        // =====================================

        modelBuilder.Entity<Employee>()
            .HasOne(employee => employee.CreatedByUser)
            .WithMany()
            .HasForeignKey(employee => employee.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Employee>()
            .HasIndex(employee => employee.CreatedByUserId);

        modelBuilder.Entity<Employee>()
            .HasIndex(employee => employee.CreatedAt);

        // =====================================
        // Salary relationships
        // =====================================

        modelBuilder.Entity<EmployeeSalary>()
            .HasOne(s => s.Employee)
            .WithMany()
            .HasForeignKey(s => s.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EmployeeSalary>()
            .HasIndex(s => new { s.EmployeeId, s.SalaryDate })
            .IsUnique()
            .HasFilter("[SalaryDate] IS NOT NULL");

        modelBuilder.Entity<EmployeeSalary>()
            .Property(s => s.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<SalaryPayment>()
            .HasOne(p => p.EmployeeSalary)
            .WithMany(s => s.Payments)
            .HasForeignKey(p => p.EmployeeSalaryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EmployeeSalary>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_EmployeeSalaries_PaidAmount",
                "[PaidAmount] >= 0 AND [PaidAmount] <= [MonthlySalary]"));

        modelBuilder.Entity<SalaryPayment>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_SalaryPayments_Amount",
                "[Amount] > 0"));

        // =====================================
        // Purchase invoice relationships
        // =====================================

        modelBuilder.Entity<PurchaseInvoice>()
            .HasOne(i => i.Supplier)
            .WithMany()
            .HasForeignKey(i => i.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseInvoice>()
            .HasOne(i => i.Currency)
            .WithMany()
            .HasForeignKey(i => i.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseInvoice>()
            .HasIndex(i => i.InvoiceNumber)
            .IsUnique();

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(i => i.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<PurchaseInvoice>()
            .Property(i => i.PaymentStatus)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<CustomerPayment>()
            .HasOne(payment => payment.SalesInvoice)
            .WithMany(invoice => invoice.CustomerPayments)
            .HasForeignKey(payment => payment.SalesInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CustomerPayment>()
            .HasOne(payment => payment.Currency)
            .WithMany()
            .HasForeignKey(payment => payment.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CustomerPayment>()
            .HasIndex(payment => new
            {
                payment.SalesInvoiceId,
                payment.PaymentDate
            });

        modelBuilder.Entity<CustomerPayment>()
            .HasIndex(payment => new
            {
                payment.CurrencyId,
                payment.PaymentDate
            });

        modelBuilder.Entity<CustomerPayment>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_CustomerPayments_Amount",
                "[Amount] > 0 AND [AmountInInvoiceCurrency] > 0 AND " +
                "[AmountUsd] >= 0 AND [AmountAfn] >= 0"));

        modelBuilder.Entity<SupplierPayment>()
            .HasOne(payment => payment.PurchaseInvoice)
            .WithMany(invoice => invoice.SupplierPayments)
            .HasForeignKey(payment => payment.PurchaseInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SupplierPayment>()
            .HasOne(payment => payment.Supplier)
            .WithMany()
            .HasForeignKey(payment => payment.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SupplierPayment>()
            .HasOne(payment => payment.Currency)
            .WithMany()
            .HasForeignKey(payment => payment.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SupplierPayment>()
            .HasIndex(payment => new
            {
                payment.SupplierId,
                payment.PaymentDate
            });

        modelBuilder.Entity<SupplierPayment>()
            .HasIndex(payment => payment.PurchaseInvoiceId);

        modelBuilder.Entity<SupplierPayment>()
            .HasIndex(payment => payment.CurrencyId);

        modelBuilder.Entity<SupplierPayment>()
            .ToTable(table => table.HasCheckConstraint(
                "CK_SupplierPayments_Amount",
                "[Amount] > 0 AND [AmountInInvoiceCurrency] > 0 AND " +
                "[AmountUsd] >= 0 AND [AmountAfn] >= 0"));

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .HasOne(i => i.PurchaseInvoice)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.PurchaseInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .HasIndex(i => i.PurchaseInvoiceId);

        // =====================================
        // Stock movements
        // =====================================

        modelBuilder.Entity<StockMovement>()
            .HasOne(m => m.Product)
            .WithMany()
            .HasForeignKey(m => m.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StockMovement>()
            .HasIndex(m => new { m.ProductId, m.CreatedAt });

        modelBuilder.Entity<StockMovement>()
            .Property(m => m.Type)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<StockMovement>()
            .Property(m => m.QuantityChange)
            .HasPrecision(18, 3);

        modelBuilder.Entity<StockMovement>()
            .Property(m => m.QuantityBefore)
            .HasPrecision(18, 3);

        modelBuilder.Entity<StockMovement>()
            .Property(m => m.QuantityAfter)
            .HasPrecision(18, 3);

        // =====================================
        // Database safety rules
        // =====================================

        modelBuilder.Entity<SalesInvoice>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_SalesInvoices_PaidAmount",
                "[PaidAmount] >= 0 AND [PaidAmount] <= [TotalAmount]"));

        modelBuilder.Entity<Product>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Products_QuantityInStock",
                "[QuantityInStock] >= 0"));

        modelBuilder.Entity<SalesInvoiceItem>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_SalesInvoiceItems_Quantity",
                "[Quantity] > 0"));

        modelBuilder.Entity<PurchaseInvoice>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_PurchaseInvoices_Amounts",
                "[SubTotal] >= 0 AND [PaidAmount] >= 0 AND [PaidAmount] <= [TotalAmount]"));

        modelBuilder.Entity<PurchaseInvoiceItem>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_PurchaseInvoiceItems_QuantityAndPrice",
                "[Quantity] > 0 AND [UnitPrice] > 0"));
    }
}
