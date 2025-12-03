using Microsoft.EntityFrameworkCore;
using MyEventos.Domain.Entities;

namespace MyEventos.Infrastructure;

public class MyEventosContext : DbContext
{
    public MyEventosContext(DbContextOptions<MyEventosContext> options) : base(options)
    {
    }

    public DbSet<Cargo> Cargos => Set<Cargo>();
    public DbSet<OrcamentoMensal> OrcamentosMensais => Set<OrcamentoMensal>();
    public DbSet<OrcamentoMensalCargo> OrcamentosMensaisCargos => Set<OrcamentoMensalCargo>();
    public DbSet<Evento> Eventos => Set<Evento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cargo>(entity =>
        {
            entity.ToTable("cargos");
            entity.HasKey(c => c.Id);
            entity.HasIndex(c => c.Nome).IsUnique();
            entity.Property(c => c.Nome).IsRequired().HasMaxLength(80);
            entity.Property(c => c.ValorUnitario).HasColumnType("decimal(12,2)").HasDefaultValue(0);

            // Seed básico: Motorista / Ajudante
            entity.HasData(
                new Cargo { Id = 1, Nome = "Motorista", ValorUnitario = 0 },
                new Cargo { Id = 2, Nome = "Ajudante", ValorUnitario = 0 }
            );
        });

        modelBuilder.Entity<OrcamentoMensal>(entity =>
        {
            entity.ToTable("orcamentos_mensais");
            entity.HasKey(o => o.Id);
            entity.HasIndex(o => new { o.Ano, o.Mes }).IsUnique();
            entity.Property(o => o.Ano).IsRequired();
            entity.Property(o => o.Mes).IsRequired();
            entity.HasMany(o => o.Cargos)
                  .WithOne(c => c.OrcamentoMensal!)
                  .HasForeignKey(c => c.OrcamentoMensalId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrcamentoMensalCargo>(entity =>
        {
            entity.ToTable("orcamentos_mensais_cargos");
            entity.HasKey(o => o.Id);
            entity.HasIndex(o => new { o.OrcamentoMensalId, o.CargoId }).IsUnique();
            entity.Property(o => o.QuantidadePlanejada).HasDefaultValue(0);
            entity.Property(o => o.ValorUnitario).HasColumnType("decimal(12,2)").HasDefaultValue(0);
            entity.Property(o => o.ValorTotalPlanejado).HasColumnType("decimal(12,2)").HasDefaultValue(0);
        });

        modelBuilder.Entity<Evento>(entity =>
        {
            entity.ToTable("eventos");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.AnoRef, e.MesRef }).HasDatabaseName("ix_evento_periodo");

            entity.Property(e => e.Data).IsRequired();
            entity.Property(e => e.AnoRef).IsRequired();
            entity.Property(e => e.MesRef).IsRequired();
            entity.Property(e => e.Descricao).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Hora).HasMaxLength(16);
            entity.Property(e => e.Responsavel).HasMaxLength(120).IsRequired();
            entity.Property(e => e.ValorPrevisto).HasColumnType("decimal(12,2)").HasDefaultValue(0);
            entity.Property(e => e.ValorConcreto).HasColumnType("decimal(12,2)");
            entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("planejado");
            entity.Property(e => e.Observacoes).HasMaxLength(500);
            entity.Property(e => e.ObservacoesFinanceiras).HasMaxLength(500);
        });

        base.OnModelCreating(modelBuilder);
    }

    public static string BuildConnectionString()
    {
        var dbPath = DatabasePath.EnsureAndGetPath();
        return $"Data Source={dbPath}";
    }
}
