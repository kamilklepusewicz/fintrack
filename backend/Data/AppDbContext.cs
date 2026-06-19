using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Account> Accounts { get; set; }
    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<ExchangeRate> ExchangeRates { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<User>()
            .Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(150);

        modelBuilder.Entity<User>()
            .Property(u => u.PasswordHash)
            .IsRequired();

        modelBuilder.Entity<Account>()
            .Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(100);

        modelBuilder.Entity<Account>()
            .Property(a => a.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3);

        modelBuilder.Entity<Account>()
            .Property(a => a.Type)
            .IsRequired()
            .HasMaxLength(50);

        modelBuilder.Entity<Account>()
            .ToTable(t =>
            {
                t.HasCheckConstraint("CK_Accounts_InitialBalance_NotNegative", "InitialBalance >= 0");
                t.HasCheckConstraint("CK_Accounts_CurrencyCode_Allowed", "CurrencyCode IN ('PLN', 'EUR', 'USD', 'GBP', 'CHF')");
            });

        modelBuilder.Entity<Category>()
            .Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(100);

        modelBuilder.Entity<Category>()
            .Property(c => c.Type)
            .IsRequired()
            .HasMaxLength(20);

        modelBuilder.Entity<Category>()
            .ToTable(t =>
            {
                t.HasCheckConstraint("CK_Categories_Type_Allowed", "Type IN ('Przychód', 'Wydatek')");
            });

        modelBuilder.Entity<Transaction>()
            .Property(t => t.Type)
            .IsRequired()
            .HasMaxLength(20);

        modelBuilder.Entity<Transaction>()
            .Property(t => t.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3);

        modelBuilder.Entity<Transaction>()
            .Property(t => t.Description)
            .HasMaxLength(250);

        modelBuilder.Entity<Transaction>()
            .ToTable(t =>
            {
                t.HasCheckConstraint("CK_Transactions_Amount_Positive", "Amount > 0");
                t.HasCheckConstraint("CK_Transactions_CurrencyCode_Allowed", "CurrencyCode IN ('PLN', 'EUR', 'USD', 'GBP', 'CHF')");
                t.HasCheckConstraint("CK_Transactions_Type_Allowed", "Type IN ('Przychód', 'Wydatek')");
            });

        modelBuilder.Entity<ExchangeRate>()
            .Property(e => e.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3);

        modelBuilder.Entity<ExchangeRate>()
            .Property(e => e.Source)
            .IsRequired()
            .HasMaxLength(50);

        modelBuilder.Entity<ExchangeRate>()
            .ToTable(t =>
            {
                t.HasCheckConstraint("CK_ExchangeRates_Rate_Positive", "Rate > 0");
                t.HasCheckConstraint("CK_ExchangeRates_CurrencyCode_Allowed", "CurrencyCode IN ('EUR', 'USD', 'GBP', 'CHF')");
            });
    }
}