using SQLite;

namespace FincaRosas.Models;

[Table("Variedad")]
public class Variedad
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull]
    public string Nombre { get; set; } = "";

    public string Color { get; set; } = "";

    public int LongitudMinCm { get; set; }

    public int LongitudMaxCm { get; set; }

    [Ignore]
    public string Descripcion => $"{Nombre} ({Color}) {LongitudMinCm}-{LongitudMaxCm} cm";
}