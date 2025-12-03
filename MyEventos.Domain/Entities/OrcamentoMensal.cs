namespace MyEventos.Domain.Entities;

public class OrcamentoMensal
{
    public int Id { get; set; }
    public int Ano { get; set; }
    public int Mes { get; set; }

    public List<OrcamentoMensalCargo> Cargos { get; set; } = new();

    public decimal TotalPlanejado() => Cargos.Sum(c => c.ValorTotalPlanejado);
}
