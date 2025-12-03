using Microsoft.EntityFrameworkCore;
using MyEventos.Domain.Entities;
using MyEventos.Infrastructure;

namespace MyEventos.Application.Services;

public class CargoService
{
    private readonly MyEventosContext _ctx;

    public CargoService(MyEventosContext ctx)
    {
        _ctx = ctx;
    }

    public async Task<Dictionary<string, Cargo>> EnsureDefaultsAsync(
        Dictionary<string, decimal> defaults,
        bool updateValues = true,
        CancellationToken ct = default)
    {
        var map = new Dictionary<string, Cargo>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in defaults)
        {
            var nome = kv.Key.Trim();
            var valor = kv.Value;
            var cargo = await _ctx.Cargos.FirstOrDefaultAsync(c => c.Nome == nome, ct);
            if (cargo is null)
            {
                cargo = new Cargo { Nome = nome, ValorUnitario = valor };
                _ctx.Cargos.Add(cargo);
            }
            else if (updateValues)
            {
                cargo.ValorUnitario = valor;
            }
            map[nome] = cargo;
        }

        await _ctx.SaveChangesAsync(ct);
        return map;
    }
}
