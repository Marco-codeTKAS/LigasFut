using LigasFutbol.Data;
using LigasFutbol.Models;
using Microsoft.EntityFrameworkCore;

namespace LigasFutbol.Services;

public class FilaTabla
{
    public Equipo Equipo { get; set; } = null!;
    public int PJ { get; set; }
    public int G { get; set; }
    public int E { get; set; }
    public int P { get; set; }
    public int GF { get; set; }
    public int GC { get; set; }
    public int Dif => GF - GC;
    public int Pts => G * 3 + E;
}

public class FilaGoleo
{
    public string Jugador { get; set; } = "";
    public string Equipo { get; set; } = "";
    public int Goles { get; set; }
}

public class LigaService(IDbContextFactory<AppDbContext> factory)
{
    // ---------- Consultas ----------

    public async Task<List<Liga>> GetLigasAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Ligas.Include(l => l.Equipos).OrderBy(l => l.Nombre).ToListAsync();
    }

    public async Task<Liga?> GetLigaAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Ligas.FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task<List<Equipo>> GetEquiposAsync(int ligaId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Equipos.Where(e => e.LigaId == ligaId).OrderBy(e => e.Nombre).ToListAsync();
    }

    public async Task<List<Jugador>> GetJugadoresAsync(int ligaId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var lista = await db.Jugadores
            .Include(j => j.Equipo)
            .Where(j => j.Equipo.LigaId == ligaId)
            .ToListAsync();
        return lista.OrderBy(j => j.Equipo.Nombre).ThenBy(j => j.Nombre).ToList();
    }

    public async Task<List<Partido>> GetPartidosAsync(int ligaId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var lista = await db.Partidos
            .Include(p => p.Local)
            .Include(p => p.Visitante)
            .Where(p => p.LigaId == ligaId)
            .ToListAsync();
        return lista.OrderBy(p => p.Jornada).ThenBy(p => p.Fecha).ToList();
    }

    public async Task<List<Gol>> GetGolesAsync(int partidoId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Goles
            .Include(g => g.Jugador).ThenInclude(j => j.Equipo)
            .Where(g => g.PartidoId == partidoId)
            .ToListAsync();
    }

    /// <summary>Tabla de posiciones: 3 pts victoria, 1 empate. Desempate: diferencia de goles, goles a favor, nombre.</summary>
    public async Task<List<FilaTabla>> GetTablaAsync(int ligaId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var equipos = await db.Equipos.Where(e => e.LigaId == ligaId).ToListAsync();
        var jugados = await db.Partidos
            .Where(p => p.LigaId == ligaId && p.GolesLocal != null && p.GolesVisitante != null)
            .ToListAsync();

        var filas = equipos.ToDictionary(e => e.Id, e => new FilaTabla { Equipo = e });

        foreach (var p in jugados)
        {
            if (!filas.TryGetValue(p.LocalId, out var l) || !filas.TryGetValue(p.VisitanteId, out var v))
                continue;

            int gl = p.GolesLocal!.Value, gv = p.GolesVisitante!.Value;
            l.PJ++; v.PJ++;
            l.GF += gl; l.GC += gv;
            v.GF += gv; v.GC += gl;

            if (gl > gv) { l.G++; v.P++; }
            else if (gl < gv) { v.G++; l.P++; }
            else { l.E++; v.E++; }
        }

        return filas.Values
            .OrderByDescending(f => f.Pts)
            .ThenByDescending(f => f.Dif)
            .ThenByDescending(f => f.GF)
            .ThenBy(f => f.Equipo.Nombre)
            .ToList();
    }

    public async Task<List<FilaGoleo>> GetGoleadoresAsync(int ligaId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var goles = await db.Goles
            .Include(g => g.Jugador).ThenInclude(j => j.Equipo)
            .Where(g => g.Partido.LigaId == ligaId)
            .ToListAsync();

        return goles
            .GroupBy(g => g.JugadorId)
            .Select(grp => new FilaGoleo
            {
                Jugador = grp.First().Jugador.Nombre,
                Equipo = grp.First().Jugador.Equipo.Nombre,
                Goles = grp.Sum(g => g.Cantidad)
            })
            .OrderByDescending(f => f.Goles)
            .ThenBy(f => f.Jugador)
            .ToList();
    }

    // ---------- Ligas ----------

    public async Task AddLigaAsync(string nombre, string temporada, string? categoria)
    {
        nombre = nombre.Trim();
        if (nombre.Length == 0) throw new InvalidOperationException("El nombre de la liga es obligatorio.");

        await using var db = await factory.CreateDbContextAsync();
        db.Ligas.Add(new Liga
        {
            Nombre = nombre,
            Temporada = temporada.Trim(),
            Categoria = string.IsNullOrWhiteSpace(categoria) ? null : categoria.Trim()
        });
        await db.SaveChangesAsync();
    }

    public async Task DeleteLigaAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        // Primero los partidos (referencian equipos con Restrict); sus goles se borran en cascada.
        await db.Partidos.Where(p => p.LigaId == id).ExecuteDeleteAsync();
        await db.Ligas.Where(l => l.Id == id).ExecuteDeleteAsync();
    }

    // ---------- Equipos y jugadores ----------

    public async Task AddEquipoAsync(int ligaId, string nombre)
    {
        nombre = nombre.Trim();
        if (nombre.Length == 0) throw new InvalidOperationException("El nombre del equipo es obligatorio.");

        await using var db = await factory.CreateDbContextAsync();
        db.Equipos.Add(new Equipo { LigaId = ligaId, Nombre = nombre });
        await db.SaveChangesAsync();
    }

    public async Task DeleteEquipoAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Partidos.Where(p => p.LocalId == id || p.VisitanteId == id).ExecuteDeleteAsync();
        await db.Equipos.Where(e => e.Id == id).ExecuteDeleteAsync();
    }

    public async Task AddJugadorAsync(int equipoId, string nombre, int? numero)
    {
        nombre = nombre.Trim();
        if (equipoId == 0) throw new InvalidOperationException("Elige un equipo.");
        if (nombre.Length == 0) throw new InvalidOperationException("El nombre del jugador es obligatorio.");

        await using var db = await factory.CreateDbContextAsync();
        db.Jugadores.Add(new Jugador { EquipoId = equipoId, Nombre = nombre, Numero = numero });
        await db.SaveChangesAsync();
    }

    public async Task DeleteJugadorAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Jugadores.Where(j => j.Id == id).ExecuteDeleteAsync(); // sus goles se borran en cascada
    }

    // ---------- Partidos y goles ----------

    public async Task AddPartidoAsync(int ligaId, int jornada, DateTime fecha, int localId, int visitanteId, string? lugar)
    {
        if (localId == 0 || visitanteId == 0) throw new InvalidOperationException("Elige equipo local y visitante.");
        if (localId == visitanteId) throw new InvalidOperationException("Local y visitante no pueden ser el mismo equipo.");
        if (jornada < 1) throw new InvalidOperationException("La jornada debe ser 1 o mayor.");

        await using var db = await factory.CreateDbContextAsync();
        var validos = await db.Equipos.CountAsync(e => e.LigaId == ligaId && (e.Id == localId || e.Id == visitanteId));
        if (validos != 2) throw new InvalidOperationException("Los equipos deben pertenecer a esta liga.");

        db.Partidos.Add(new Partido
        {
            LigaId = ligaId,
            Jornada = jornada,
            Fecha = fecha,
            LocalId = localId,
            VisitanteId = visitanteId,
            Lugar = string.IsNullOrWhiteSpace(lugar) ? null : lugar.Trim()
        });
        await db.SaveChangesAsync();
    }

    public async Task SetResultadoAsync(int partidoId, int? golesLocal, int? golesVisitante)
    {
        if ((golesLocal is null) != (golesVisitante is null))
            throw new InvalidOperationException("Captura ambos marcadores o deja ambos vacíos.");
        if (golesLocal < 0 || golesVisitante < 0)
            throw new InvalidOperationException("Los goles no pueden ser negativos.");

        await using var db = await factory.CreateDbContextAsync();
        await db.Partidos.Where(p => p.Id == partidoId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.GolesLocal, golesLocal)
                .SetProperty(p => p.GolesVisitante, golesVisitante));
    }

    public async Task DeletePartidoAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Partidos.Where(p => p.Id == id).ExecuteDeleteAsync();
    }

    public async Task AddGolAsync(int partidoId, int jugadorId, int cantidad)
    {
        if (partidoId == 0) throw new InvalidOperationException("Elige un partido.");
        if (jugadorId == 0) throw new InvalidOperationException("Elige un jugador.");
        if (cantidad < 1) throw new InvalidOperationException("La cantidad de goles debe ser 1 o mayor.");

        await using var db = await factory.CreateDbContextAsync();
        var partido = await db.Partidos.FirstOrDefaultAsync(p => p.Id == partidoId)
            ?? throw new InvalidOperationException("Partido no encontrado.");
        var jugador = await db.Jugadores.FirstOrDefaultAsync(j => j.Id == jugadorId)
            ?? throw new InvalidOperationException("Jugador no encontrado.");

        if (jugador.EquipoId != partido.LocalId && jugador.EquipoId != partido.VisitanteId)
            throw new InvalidOperationException("El jugador no pertenece a ninguno de los equipos del partido.");

        db.Goles.Add(new Gol { PartidoId = partidoId, JugadorId = jugadorId, Cantidad = cantidad });
        await db.SaveChangesAsync();
    }

    public async Task DeleteGolAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Goles.Where(g => g.Id == id).ExecuteDeleteAsync();
    }
}
