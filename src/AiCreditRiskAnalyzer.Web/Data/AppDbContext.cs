using AiCreditRiskAnalyzer.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AiCreditRiskAnalyzer.Data;

/// <summary>
/// Контекст бази даних застосунку. Використовується Entity Framework Core + SQLite.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    /// <summary>Профілі клієнтів, що подавались на аудит.</summary>
    public DbSet<ClientProfileEntity> ClientProfiles => Set<ClientProfileEntity>();

    /// <summary>Результати кредитних аудитів.</summary>
    public DbSet<AuditResultEntity> AuditResults => Set<AuditResultEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ClientProfileEntity>(b =>
        {
            b.HasKey(e => e.Id);
            b.Property(e => e.Job).HasMaxLength(50).IsRequired();
            b.Property(e => e.Note).HasMaxLength(120);
            b.Property(e => e.MonthlyIncome).HasColumnType("decimal(12,2)");
            b.Property(e => e.CreditAmount).HasColumnType("decimal(12,2)");

            // Зв'язок 1:1 між профілем клієнта та результатом аудиту
            b.HasOne(e => e.AuditResult)
             .WithOne(r => r.ClientProfile)
             .HasForeignKey<AuditResultEntity>(r => r.ClientProfileId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditResultEntity>(b =>
        {
            b.HasKey(e => e.Id);
            b.Property(e => e.Mode).HasMaxLength(20).IsRequired();
            b.Property(e => e.Warning).HasMaxLength(500);
            b.Property(e => e.FeatureImpactsJson).IsRequired();
        });
    }
}
