using System.ComponentModel.DataAnnotations;

namespace MyEventos.Domain.Entities;

public class Cargo
{
    public int Id { get; set; }

    [MaxLength(80)]
    [Required]
    public string Nome { get; set; } = string.Empty;

    public decimal ValorUnitario { get; set; }
}
