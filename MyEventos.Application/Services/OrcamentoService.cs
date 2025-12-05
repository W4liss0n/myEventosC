using Microsoft.EntityFrameworkCore;
using MyEventos.Domain.Entities;
using MyEventos.Infrastructure;

namespace MyEventos.Application.Services;

public class OrcamentoService
{
    private readonly MyEventosContext _ctx;
    private readonly CargoService _cargoService;

    public OrcamentoService(MyEventosContext ctx, CargoService cargoService)
    {
        _ctx = ctx;
        _cargoService = cargoService;
    }

    public async Task SetFinanceSnapshotAsync(
        int year,
        decimal valorMotorista,
        decimal valorAjudante,
        Dictionary<string, List<int>> quantidades,
        CancellationToken ct = default)
    {
        var defaults = CargoDefaults.BuildDefaults(valorMotorista, valorAjudante);
        var cargos = await _cargoService.EnsureDefaultsAsync(defaults, updateValues: true, ct);
        var driver = cargos[CargoDefaults.Motorista];
        var helper = cargos[CargoDefaults.Ajudante];

        foreach (var month in MonthInfos.All)
        {
            var idx = month.Index - 1;
            var mes = month.Index;
            var orc = await _ctx.OrcamentosMensais
                .Include(o => o.Cargos)
                .FirstOrDefaultAsync(o => o.Ano == year && o.Mes == mes, ct);

            if (orc is null)
            {
                orc = new OrcamentoMensal { Ano = year, Mes = mes };
                _ctx.OrcamentosMensais.Add(orc);
            }

            await UpsertCargoAsync(orc, driver, GetQtd(quantidades, "motoristas", idx));
            await UpsertCargoAsync(orc, helper, GetQtd(quantidades, "ajudantes", idx));
        }

        await _ctx.SaveChangesAsync(ct);
    }

    public async Task<FinanceSnapshot> GetFinanceSnapshotAsync(int year, CancellationToken ct = default)
    {
        await _cargoService.EnsureDefaultsAsync(CargoDefaults.BuildDefaults(0, 0), updateValues: false, ct);

        var cargos = await _ctx.Cargos.ToDictionaryAsync(c => c.Nome, c => c, ct);
        var orcs = await _ctx.OrcamentosMensais
            .Include(o => o.Cargos).ThenInclude(c => c.Cargo)
            .Where(o => o.Ano == year)
            .ToListAsync(ct);

        var snapshot = new FinanceSnapshot
        {
            ValorMotorista = cargos.TryGetValue(CargoDefaults.Motorista, out var d) ? d.ValorUnitario : 0,
            ValorAjudante = cargos.TryGetValue(CargoDefaults.Ajudante, out var h) ? h.ValorUnitario : 0,
        };

        foreach (var orc in orcs)
        {
            var idx = orc.Mes - 1;
            foreach (var item in orc.Cargos)
            {
                var nome = item.Cargo?.Nome ?? string.Empty;
                if (nome.Equals(CargoDefaults.Ajudante, StringComparison.OrdinalIgnoreCase) ||
                    nome.StartsWith("ajud", StringComparison.OrdinalIgnoreCase))
                    snapshot.QuantidadesAjudantes[idx] = item.QuantidadePlanejada;
                else if (nome.Equals(CargoDefaults.Motorista, StringComparison.OrdinalIgnoreCase) ||
                         nome.StartsWith("motor", StringComparison.OrdinalIgnoreCase))
                    snapshot.QuantidadesMotoristas[idx] = item.QuantidadePlanejada;
                snapshot.TotaisMes[idx] += item.ValorTotalPlanejado;
            }
        }

        return snapshot;
    }

    public async Task<decimal> TotalOrcamentoMesAsync(int year, int month, CancellationToken ct = default)
    {
        var orc = await _ctx.OrcamentosMensais
            .Include(o => o.Cargos)
            .FirstOrDefaultAsync(o => o.Ano == year && o.Mes == month, ct);

        return orc?.TotalPlanejado() ?? 0;
    }

    private async Task UpsertCargoAsync(OrcamentoMensal orc, Cargo cargo, int quantidade)
    {
        var existing = orc.Cargos.FirstOrDefault(c => c.CargoId == cargo.Id);
        if (existing is null)
        {
            existing = new OrcamentoMensalCargo
            {
                Cargo = cargo,
                CargoId = cargo.Id,
                QuantidadePlanejada = Math.Max(0, quantidade),
                ValorUnitario = cargo.ValorUnitario
            };
            existing.RecalcularTotal();
            orc.Cargos.Add(existing);
        }
        else
        {
            existing.QuantidadePlanejada = Math.Max(0, quantidade);
            existing.ValorUnitario = cargo.ValorUnitario;
            existing.RecalcularTotal();
            _ctx.OrcamentosMensaisCargos.Update(existing);
        }
    }

    private static int GetQtd(Dictionary<string, List<int>> map, string key, int idx)
    {
        return map.TryGetValue(key, out var list) && idx < list.Count ? list[idx] : 0;
    }
}

public record FinanceSnapshot
{
    public decimal ValorMotorista { get; set; }
    public decimal ValorAjudante { get; set; }
    public List<int> QuantidadesAjudantes { get; set; } = Enumerable.Repeat(0, 12).ToList();
    public List<int> QuantidadesMotoristas { get; set; } = Enumerable.Repeat(0, 12).ToList();
    public List<decimal> TotaisMes { get; set; } = Enumerable.Repeat(0m, 12).ToList();
}
