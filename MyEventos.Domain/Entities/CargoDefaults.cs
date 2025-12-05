using System.Collections.Generic;

namespace MyEventos.Domain.Entities;

public static class CargoDefaults
{
    public const int MotoristaId = 1;
    public const int AjudanteId = 2;

    public const string Motorista = "Motorista";
    public const string Ajudante = "Ajudante";

    public const string MotoristaPlural = "Motoristas";
    public const string AjudantePlural = "Ajudantes";

    public static Dictionary<string, decimal> BuildDefaults(decimal motorista, decimal ajudante) =>
        new Dictionary<string, decimal>
        {
            { Motorista, motorista },
            { Ajudante, ajudante }
        };
}
