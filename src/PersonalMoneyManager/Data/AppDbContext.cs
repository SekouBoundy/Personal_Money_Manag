using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using PersonalMoneyManager.Models;

namespace PersonalMoneyManager.Data;

public class AppDbContext : DbContext
{
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<RecurringTransaction> RecurringTransactions => Set<RecurringTransaction>();
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
    public DbSet<Debt> Debts => Set<Debt>();
    public DbSet<Setting> Settings => Set<Setting>();

    // Business Money Manager entities
    public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();
    public DbSet<WorkspaceConfig> WorkspaceConfigs => Set<WorkspaceConfig>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<AiChatMessage> AiChatMessages => Set<AiChatMessage>();

    public static string DatabasePath
    {
        get
        {
            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BizFlowMoneyManager");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "bizflow_money_manager.db");
        }
    }

    public static AppDbContext Create() => new();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={DatabasePath}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Currency>().HasKey(c => c.Code);
        modelBuilder.Entity<Setting>().HasKey(s => s.Key);

        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.Account)
            .WithMany()
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.ToAccount)
            .WithMany()
            .HasForeignKey(t => t.ToAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.Category)
            .WithMany()
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
