namespace MyEventos.Domain.Entities;

public class OrcamentoMensalCargo
{
    public int Id { get; set; }

    public int OrcamentoMensalId { get; set; }
    public OrcamentoMensal? OrcamentoMensal { get; set; }

    public int CargoId { get; set; }
    public Cargo? Cargo { get; set; }

    public int QuantidadePlanejada { get; set; }
    public decimal ValorUnitario { get; set; }
    public decimal ValorTotalPlanejado { get; set; }

    public void RecalcularTotal()
    {
        ValorTotalPlanejado = (QuantidadePlanejada <= 0 ? 0 : QuantidadePlanejada) * ValorUnitario;
    }
}
