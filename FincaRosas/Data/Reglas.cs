using FincaRosas.Models;

namespace FincaRosas.Data;

public record ResumenCaja(int Bonches, int Tallos, List<string> Variedades, int Rechazados);

public static class Reglas
{
    // QB máximo 4 bonches, HB máximo 8
    public static int CapacidadMaxima(string tipoCaja) => tipoCaja == "HB" ? 8 : 4;

    // 25 tallos por bonche, 20 si mide 80 cm o más
    public static int CalcularTallos(int longitudCm) => longitudCm >= 80 ? 20 : 25;

    public static bool LongitudValida(Variedad v, int longitudCm) =>
        longitudCm >= v.LongitudMinCm && longitudCm <= v.LongitudMaxCm;

    // Los rechazados no cuentan para bonches, tallos ni variedades
    public static ResumenCaja Resumir(IEnumerable<Bonche> bonches)
    {
        var lista = bonches.ToList();
        var validos = lista.Where(b => !b.Rechazado).ToList();
        return new ResumenCaja(
            validos.Count,
            validos.Sum(b => b.Tallos),
            validos.Select(b => b.VariedadNombre).Distinct().OrderBy(n => n).ToList(),
            lista.Count - validos.Count);
    }
}