using SQLite;

namespace FincaRosas.Models;

public static class EstadosCaja
{
    public const string Armando = "Armando";
    public const string Cerrada = "Cerrada";
}

[Table("Caja")]
public class Caja
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public string Cliente { get; set; } = "";

    // QB = Quarter Box, HB = Half Box
    [NotNull]
    public string TipoCaja { get; set; } = "QB";

    [NotNull, Unique]
    public string CodigoEtiqueta { get; set; } = "";

    [NotNull]
    public string Estado { get; set; } = EstadosCaja.Armando;

    public DateTime? FechaCierre { get; set; }

    public string? MotivoReapertura { get; set; }

    public DateTime? FechaReapertura { get; set; }

    [Ignore]
    public string Resumen { get; set; } = "";

    [Ignore]
    public bool EstaCerrada => Estado == EstadosCaja.Cerrada;

    [Ignore]
    public int CapacidadMaxima => Data.Reglas.CapacidadMaxima(TipoCaja);
}