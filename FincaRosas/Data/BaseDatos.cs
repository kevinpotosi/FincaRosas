using SQLite;
using FincaRosas.Models;

namespace FincaRosas.Data;

public class BaseDatos
{
    private SQLiteAsyncConnection? _db;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private static readonly string RutaDb =
        Path.Combine(FileSystem.AppDataDirectory, "fincarosas.db3");

    private const SQLiteOpenFlags Flags =
        SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache;

    private async Task<SQLiteAsyncConnection> Db()
    {
        if (_db != null) return _db;

        await _lock.WaitAsync();
        try
        {
            if (_db != null) return _db;

            var db = new SQLiteAsyncConnection(RutaDb, Flags);
            await db.CreateTableAsync<Variedad>();
            await db.CreateTableAsync<Caja>();
            await db.CreateTableAsync<Bonche>();

            if (await db.Table<Variedad>().CountAsync() == 0)
            {
                await db.InsertAllAsync(new List<Variedad>
                {
                    new() { Nombre = "Freedom",    Color = "Rojo",     LongitudMinCm = 40, LongitudMaxCm = 90 },
                    new() { Nombre = "Explorer",   Color = "Rojo",     LongitudMinCm = 50, LongitudMaxCm = 100 },
                    new() { Nombre = "Mondial",    Color = "Blanco",   LongitudMinCm = 40, LongitudMaxCm = 90 },
                    new() { Nombre = "Vendela",    Color = "Crema",    LongitudMinCm = 40, LongitudMaxCm = 80 },
                    new() { Nombre = "Pink Floyd", Color = "Fucsia",   LongitudMinCm = 50, LongitudMaxCm = 90 },
                    new() { Nombre = "Brighton",   Color = "Amarillo", LongitudMinCm = 40, LongitudMaxCm = 70 }
                });
            }

            _db = db;
            return _db;
        }
        finally
        {
            _lock.Release();
        }
    }

    // ---------- Variedades ----------
    public async Task<List<Variedad>> GetVariedadesAsync() =>
        await (await Db()).Table<Variedad>().OrderBy(v => v.Nombre).ToListAsync();

    private async Task CompletarNombresAsync(List<Bonche> bonches)
    {
        var variedades = await GetVariedadesAsync();
        var nombres = variedades.ToDictionary(v => v.Id, v => v.Nombre);
        foreach (var b in bonches)
            b.VariedadNombre = nombres.TryGetValue(b.VariedadId, out var n) ? n : "¿?";
    }

    // ---------- Cajas ----------
    public async Task<List<Caja>> GetCajasAsync()
    {
        var db = await Db();
        var cajas = await db.Table<Caja>().OrderByDescending(c => c.Id).ToListAsync();
        var bonches = await db.Table<Bonche>().ToListAsync();
        await CompletarNombresAsync(bonches);

        foreach (var c in cajas)
        {
            var r = Reglas.Resumir(bonches.Where(b => b.CajaId == c.Id));
            c.Resumen = $"{c.TipoCaja} · {c.Estado} · {r.Bonches}/{c.CapacidadMaxima} bonches · " +
                        $"{r.Tallos} tallos · {r.Variedades.Count} variedades";
        }
        return cajas;
    }

    public async Task<Caja?> GetCajaAsync(int id) =>
        await (await Db()).FindAsync<Caja>(id);

    public async Task<string?> CrearCajaAsync(Caja caja)
    {
        var db = await Db();
        if (string.IsNullOrWhiteSpace(caja.Cliente)) return "Ingrese el cliente.";
        if (caja.TipoCaja != "QB" && caja.TipoCaja != "HB") return "El tipo de caja debe ser QB o HB.";
        if (string.IsNullOrWhiteSpace(caja.CodigoEtiqueta)) return "Ingrese el código de etiqueta.";

        string codigo = caja.CodigoEtiqueta;
        if (await db.Table<Caja>().Where(c => c.CodigoEtiqueta == codigo).CountAsync() > 0)
            return "Ya existe una caja con ese código de etiqueta.";

        caja.Estado = EstadosCaja.Armando;
        await db.InsertAsync(caja);
        return null;
    }

    public async Task<string?> CerrarCajaAsync(Caja caja)
    {
        var db = await Db();
        int id = caja.Id;
        int total = await db.Table<Bonche>().CountAsync(b => b.CajaId == id);
        int validos = await db.Table<Bonche>().CountAsync(b => b.CajaId == id && b.Rechazado == false);

        if (total == 0) return "No se puede cerrar una caja vacía.";
        if (validos == 0) return "No se puede cerrar una caja que solo contiene bonches rechazados.";

        caja.Estado = EstadosCaja.Cerrada;
        caja.FechaCierre = DateTime.Now;
        await db.UpdateAsync(caja);
        return null;
    }

    public async Task<string?> ReabrirCajaAsync(Caja caja, string? motivo)
    {
        if (!caja.EstaCerrada) return "La caja no está cerrada.";
        if (string.IsNullOrWhiteSpace(motivo)) return "El motivo de reapertura es obligatorio.";

        caja.Estado = EstadosCaja.Armando;
        caja.FechaCierre = null;
        caja.MotivoReapertura = motivo.Trim();
        caja.FechaReapertura = DateTime.Now;
        await (await Db()).UpdateAsync(caja);
        return null;
    }

    // ---------- Bonches ----------
    public async Task<List<Bonche>> GetBonchesAsync(int cajaId)
    {
        var lista = await (await Db()).Table<Bonche>()
            .Where(b => b.CajaId == cajaId).OrderBy(b => b.Id).ToListAsync();
        await CompletarNombresAsync(lista);
        return lista;
    }

    public async Task<Bonche?> GetBoncheAsync(int id) =>
        await (await Db()).FindAsync<Bonche>(id);

    public async Task<int> ContarBonchesAsync() =>
        await (await Db()).Table<Bonche>().CountAsync();

    public async Task<string?> GuardarBoncheAsync(Bonche b)
    {
        var db = await Db();

        var caja = await db.FindAsync<Caja>(b.CajaId);
        if (caja == null) return "La caja no existe.";
        if (caja.EstaCerrada) return "La caja está cerrada. Reábrala indicando el motivo para poder editarla.";

        var variedad = await db.FindAsync<Variedad>(b.VariedadId);
        if (variedad == null) return "Seleccione una variedad válida.";
        if (string.IsNullOrWhiteSpace(b.Bloque)) return "Ingrese el bloque.";
        if (string.IsNullOrWhiteSpace(b.Cosechador)) return "Ingrese el cosechador.";

        if (!Reglas.LongitudValida(variedad, b.LongitudCm))
            return $"La longitud de {variedad.Nombre} debe estar entre " +
                   $"{variedad.LongitudMinCm} y {variedad.LongitudMaxCm} cm.";

        if (b.Rechazado)
        {
            if (string.IsNullOrWhiteSpace(b.CausaRechazo)) return "Indique la causa del rechazo.";
        }
        else
        {
            b.CausaRechazo = null;
            int cajaId = b.CajaId;
            int boncheId = b.Id;
            int validos = await db.Table<Bonche>()
                .CountAsync(x => x.CajaId == cajaId && x.Rechazado == false && x.Id != boncheId);

            if (validos >= caja.CapacidadMaxima)
                return $"Una caja {caja.TipoCaja} admite máximo {caja.CapacidadMaxima} bonches " +
                       "(los rechazados no cuentan).";
        }

        b.Tallos = Reglas.CalcularTallos(b.LongitudCm);

        if (b.Id == 0) await db.InsertAsync(b);
        else await db.UpdateAsync(b);
        return null;
    }

    public async Task<string?> EliminarBoncheAsync(Bonche b)
    {
        var db = await Db();
        var caja = await db.FindAsync<Caja>(b.CajaId);
        if (caja != null && caja.EstaCerrada)
            return "La caja está cerrada. Reábrala indicando el motivo para poder editarla.";
        await db.DeleteAsync(b);
        return null;
    }

    // ---------- Reporte ----------
    public async Task<List<Bonche>> GetRechazadosAsync()
    {
        var db = await Db();
        var lista = await db.Table<Bonche>().Where(b => b.Rechazado == true).ToListAsync();
        await CompletarNombresAsync(lista);

        var cajas = (await db.Table<Caja>().ToListAsync()).ToDictionary(c => c.Id, c => c.CodigoEtiqueta);
        foreach (var b in lista)
            b.CodigoCaja = cajas.TryGetValue(b.CajaId, out var c) ? c : "¿?";

        return lista;
    }
}