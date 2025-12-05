using System;
using System.ComponentModel.DataAnnotations;

namespace MyEventos.Domain.Entities;

public class Evento
{
    public int Id { get; set; }

    [Required]
    public DateOnly Data { get; set; }

    public int AnoRef { get; set; }
    public int MesRef { get; set; }

    [MaxLength(200)]
    [Required]
    public string Descricao { get; set; } = string.Empty;

    [MaxLength(16)]
    public string? Hora { get; set; }

    [MaxLength(120)]
    [Required]
    public string Responsavel { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? Departamento { get; set; }

    public decimal ValorPrevisto { get; set; }
    public decimal? ValorConcreto { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = EventoStatusHelper.DefaultStorage;

    public Guid? RecurrenceId { get; set; }

    [MaxLength(500)]
    public string? Observacoes { get; set; }

    public DateOnly? DataPagamento { get; set; }

    [MaxLength(500)]
    public string? ObservacoesFinanceiras { get; set; }

    public void SincronizarPeriodo()
    {
        AnoRef = Data.Year;
        MesRef = Data.Month;
    }

    public void NormalizarValores()
    {
        if (ValorPrevisto < 0) ValorPrevisto = 0;
        if (ValorConcreto is < 0) ValorConcreto = 0;
    }
}
