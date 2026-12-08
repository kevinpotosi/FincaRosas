using SQLite;

namespace FincaRosas.Models;

[Table("Bonche")]
public class Bonche
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed, NotNull]
    public int CajaId { get; set; }

    [Indexed, NotNull]
    public int VariedadId { get; set; }

    [NotNull]
    public string Bloque { get; set; } = "";

    [NotNull]
    public string Cosechador { get; set; } = "";

    public int Tallos { get; set; }

    public int LongitudCm { get; set; }

    public bool Rechazado { get; set; }

    public string? CausaRechazo { get; set; }

    // Campos solo para mostrar (no se guardan en la BD)
    [Ignore]
    public string VariedadNombre { get; set; } = "";

    [Ignore]
    public string CodigoCaja { get; set; } = "";

    [Ignore]
    public string Detalle => $"Bloque {Bloque} · {Cosechador}";

    [Ignore]
    public string Medidas => $"{LongitudCm} cm · {Tallos} tallos";

    [Ignore]
    public string EstadoTexto => Rechazado ? $"RECHAZADO: {CausaRechazo}" : "OK";
}