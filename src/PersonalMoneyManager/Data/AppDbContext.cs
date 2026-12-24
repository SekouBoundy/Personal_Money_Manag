using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Data;

public class AppDbContext : DbContext
{
    public static string DatabasePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PersonalMoneyManager",
        "personal_money_manager.db");

    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<RecurringTransaction> RecurringTransactions => Set<RecurringTransaction>();
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
    public DbSet<Debt> Debts => Set<Debt>();
    public DbSet<Setting> Settings => Set<Setting>();

    public static AppDbContext Create()
    {
        var dir = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        return new AppDbContext();
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={DatabasePath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Currency>(e =>
        {
            e.HasKey(c => c.Code);
            e.Property(c => c.Code).HasMaxLength(10);
            e.Property(c => c.RateToBase).HasConversion<double>();
        });

        modelBuilder.Entity<Setting>(e =>
        {
            e.HasKey(s => s.Key);
        });

        modelBuilder.Entity<Account>(e =>
        {
            e.Property(a => a.InitialBalance).HasConversion<double>();
            e.HasOne(a => a.Currency)
                .WithMany()
                .HasForeignKey(a => a.CurrencyCode)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Transaction>(e =>
        {
            e.Property(t => t.Amount).HasConversion<double>();
            e.Property(t => t.ExchangeRateSnapshot).HasConversion<double>();

            e.HasOne(t => t.Account)
                .WithMany(a => a.Transactions)
                .HasForeignKey(t => t.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(t => t.ToAccount)
                .WithMany()
                .HasForeignKey(t => t.ToAccountId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(t => t.Category)
                .WithMany(c => c.Transactions)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(t => t.Currency)
                .WithMany()
                .HasForeignKey(t => t.CurrencyCode)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(t => t.Date);
            e.HasIndex(t => t.Type);
        });

        modelBuilder.Entity<Budget>(e =>
        {
            e.Property(b => b.LimitAmount).HasConversion<double>();
            e.HasOne(b => b.Category)
                .WithMany(c => c.Budgets)
                .HasForeignKey(b => b.CategoryId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(b => b.Currency)
                .WithMany()
                .HasForeignKey(b => b.CurrencyCode)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(b => new { b.CategoryId, b.Year, b.Month }).IsUnique();
        });

        modelBuilder.Entity<RecurringTransaction>(e =>
        {
            e.Property(r => r.Amount).HasConversion<double>();
            e.HasOne(r => r.Account)
                .WithMany()
                .HasForeignKey(r => r.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Category)
                .WithMany()
                .HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Currency)
                .WithMany()
                .HasForeignKey(r => r.CurrencyCode)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SavingsGoal>(e =>
        {
            e.Property(g => g.TargetAmount).HasConversion<double>();
            e.Property(g => g.CurrentAmount).HasConversion<double>();
            e.HasOne(g => g.Currency)
                .WithMany()
                .HasForeignKey(g => g.CurrencyCode)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Debt>(e =>
        {
            e.Property(d => d.TotalAmount).HasConversion<double>();
            e.Property(d => d.PaidAmount).HasConversion<double>();
            e.HasOne(d => d.Currency)
                .WithMany()
                .HasForeignKey(d => d.CurrencyCode)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
