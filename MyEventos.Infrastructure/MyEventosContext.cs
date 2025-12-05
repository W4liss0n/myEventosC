using System;
using Microsoft.EntityFrameworkCore;
using MyEventos.Domain.Entities;

namespace MyEventos.Infrastructure;

public class MyEventosContext : DbContext
{
    private static bool _eventosSchemaChecked;

    public MyEventosContext(DbContextOptions<MyEventosContext> options) : base(options)
    {
        EnsureEventosSchema();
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
                new Cargo { Id = CargoDefaults.MotoristaId, Nome = CargoDefaults.Motorista, ValorUnitario = 0 },
                new Cargo { Id = CargoDefaults.AjudanteId, Nome = CargoDefaults.Ajudante, ValorUnitario = 0 }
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
            entity.HasIndex(e => e.RecurrenceId).HasDatabaseName("ix_evento_recurrence");

            entity.Property(e => e.Data).IsRequired();
            entity.Property(e => e.AnoRef).IsRequired();
            entity.Property(e => e.MesRef).IsRequired();
            entity.Property(e => e.Descricao).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Hora).HasMaxLength(16);
            entity.Property(e => e.Responsavel).HasMaxLength(120).IsRequired();
            entity.Property(e => e.Departamento).HasMaxLength(120);
            entity.Property(e => e.ValorPrevisto).HasColumnType("decimal(12,2)").HasDefaultValue(0);
            entity.Property(e => e.ValorConcreto).HasColumnType("decimal(12,2)");
            entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue(EventoStatusHelper.DefaultStorage);
            entity.Property(e => e.RecurrenceId);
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

    private void EnsureEventosSchema()
    {
        if (_eventosSchemaChecked) return;
        _eventosSchemaChecked = true;

        try
        {
            Database.OpenConnection();
            using var command = Database.GetDbConnection().CreateCommand();
            command.CommandText = "PRAGMA table_info('eventos');";
            using var reader = command.ExecuteReader();
            var hasDepartamento = false;
            while (reader.Read())
            {
                if (reader["name"]?.ToString()?.Equals("Departamento", StringComparison.OrdinalIgnoreCase) == true)
                {
                    hasDepartamento = true;
                    break;
                }
            }
            reader.Close();

            if (!hasDepartamento)
            {
                command.CommandText = "ALTER TABLE eventos ADD COLUMN Departamento TEXT;";
                command.ExecuteNonQuery();
            }
        }
        catch
        {
            // no-op: evita falha de inicialização se tabela ainda não existir
        }
        finally
        {
            Database.CloseConnection();
        }
    }
}
