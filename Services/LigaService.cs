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

/// <summary>
/// Todas las operaciones que modifican datos de una liga reciben el <c>ligaId</c> del administrador
/// (tomado de su sesión) y comprueban que lo que se toca pertenece a esa liga.
/// </summary>
public class LigaService(IDbContextFactory<AppDbContext> factory, IConfiguration cfg)
{
    // =====================================================================
    //  Consultas
    // =====================================================================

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

    /// <summary>Ficha del jugador con su equipo y su liga.</summary>
    public async Task<Jugador?> GetJugadorAsync(int jugadorId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Jugadores
            .Include(j => j.Equipo).ThenInclude(e => e.Liga)
            .FirstOrDefaultAsync(j => j.Id == jugadorId);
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

    public async Task<List<Partido>> GetPartidosEquipoAsync(int equipoId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var lista = await db.Partidos
            .Include(p => p.Local)
            .Include(p => p.Visitante)
            .Where(p => p.LocalId == equipoId || p.VisitanteId == equipoId)
            .ToListAsync();
        return lista.OrderBy(p => p.Fecha).ThenBy(p => p.Jornada).ToList();
    }

    public async Task<List<Gol>> GetGolesAsync(int partidoId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Goles
            .Include(g => g.Jugador).ThenInclude(j => j.Equipo)
            .Where(g => g.PartidoId == partidoId)
            .ToListAsync();
    }

    public async Task<List<Sancion>> GetSancionesLigaAsync(int ligaId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var lista = await db.Sanciones
            .Include(s => s.Jugador).ThenInclude(j => j.Equipo)
            .Include(s => s.Partido).ThenInclude(p => p!.Local)
            .Include(s => s.Partido).ThenInclude(p => p!.Visitante)
            .Where(s => s.Jugador.Equipo.LigaId == ligaId)
            .ToListAsync();
        return lista.OrderByDescending(s => s.Fecha).ThenByDescending(s => s.Id).ToList();
    }

    public async Task<List<Sancion>> GetSancionesJugadorAsync(int jugadorId)
    {
        await using var db = await factory.CreateDbContextAsync();
        var lista = await db.Sanciones
            .Include(s => s.Partido).ThenInclude(p => p!.Local)
            .Include(s => s.Partido).ThenInclude(p => p!.Visitante)
            .Where(s => s.JugadorId == jugadorId)
            .ToListAsync();
        return lista.OrderByDescending(s => s.Fecha).ThenByDescending(s => s.Id).ToList();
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

    // =====================================================================
    //  Ligas  (solo administrador del sistema)
    // =====================================================================

    public const int MaxJugadoresPermitido = 60;

    static void ValidarMaximo(TipoLiga tipo, int max)
    {
        if (max < tipo.JugadoresEnCancha())
            throw new InvalidOperationException(
                $"El máximo por equipo no puede ser menor a los jugadores en cancha ({tipo.JugadoresEnCancha()} en {tipo.Etiqueta()}).");
        if (max > MaxJugadoresPermitido)
            throw new InvalidOperationException($"El máximo por equipo no puede pasar de {MaxJugadoresPermitido}.");
    }

    public async Task AddLigaAsync(string nombre, string temporada, string? categoria,
        TipoLiga tipo, int maxJugadoresPorEquipo)
    {
        nombre = nombre.Trim();
        if (nombre.Length == 0) throw new InvalidOperationException("El nombre de la liga es obligatorio.");
        ValidarMaximo(tipo, maxJugadoresPorEquipo);

        await using var db = await factory.CreateDbContextAsync();
        db.Ligas.Add(new Liga
        {
            Nombre = nombre,
            Temporada = temporada.Trim(),
            Categoria = string.IsNullOrWhiteSpace(categoria) ? null : categoria.Trim(),
            Tipo = tipo,
            MaxJugadoresPorEquipo = maxJugadoresPorEquipo
        });
        await db.SaveChangesAsync();
    }

    public async Task UpdateMaxJugadoresAsync(int ligaId, int maxJugadoresPorEquipo)
    {
        await using var db = await factory.CreateDbContextAsync();
        var liga = await db.Ligas.FirstOrDefaultAsync(l => l.Id == ligaId)
            ?? throw new InvalidOperationException("Liga no encontrada.");
        ValidarMaximo(liga.Tipo, maxJugadoresPorEquipo);

        var cuentas = await db.Jugadores
            .Where(j => j.LigaId == ligaId)
            .GroupBy(j => j.EquipoId)
            .Select(g => g.Count())
            .ToListAsync();
        var mayor = cuentas.Count == 0 ? 0 : cuentas.Max();
        if (maxJugadoresPorEquipo < mayor)
            throw new InvalidOperationException(
                $"Hay un equipo con {mayor} jugadores; el máximo no puede ser menor.");

        liga.MaxJugadoresPorEquipo = maxJugadoresPorEquipo;
        await db.SaveChangesAsync();
    }

    public async Task DeleteLigaAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        // Primero los partidos (referencian equipos con Restrict). El resto se borra en cascada:
        // equipos, jugadores, goles, sanciones y los usuarios de esa liga.
        await db.Partidos.Where(p => p.LigaId == id).ExecuteDeleteAsync();
        await db.Ligas.Where(l => l.Id == id).ExecuteDeleteAsync();
    }

    // =====================================================================
    //  Equipos y jugadores  (administrador de liga)
    // =====================================================================

    public async Task AddEquipoAsync(int ligaId, string nombre)
    {
        nombre = nombre.Trim();
        if (nombre.Length == 0) throw new InvalidOperationException("El nombre del equipo es obligatorio.");

        await using var db = await factory.CreateDbContextAsync();
        db.Equipos.Add(new Equipo { LigaId = ligaId, Nombre = nombre });
        await db.SaveChangesAsync();
    }

    public async Task DeleteEquipoAsync(int ligaId, int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (!await db.Equipos.AnyAsync(e => e.Id == id && e.LigaId == ligaId))
            throw new InvalidOperationException("Equipo no encontrado en tu liga.");

        await db.Partidos
            .Where(p => p.LigaId == ligaId && (p.LocalId == id || p.VisitanteId == id))
            .ExecuteDeleteAsync();
        await db.Equipos.Where(e => e.Id == id && e.LigaId == ligaId).ExecuteDeleteAsync();
    }

    public async Task AddJugadorAsync(int ligaId, int equipoId, string nombre, int? numero, string curp)
    {
        nombre = nombre.Trim();
        if (equipoId == 0) throw new InvalidOperationException("Elige un equipo.");
        if (nombre.Length == 0) throw new InvalidOperationException("El nombre del jugador es obligatorio.");

        curp = Curp.Normalizar(curp);
        var validarDigito = cfg["Curp:ValidarDigitoVerificador"] != "false";
        var errorCurp = Curp.Validar(curp, validarDigito);
        if (errorCurp is not null) throw new InvalidOperationException(errorCurp);

        await using var db = await factory.CreateDbContextAsync();
        var equipo = await db.Equipos.Include(e => e.Liga)
                         .FirstOrDefaultAsync(e => e.Id == equipoId && e.LigaId == ligaId)
                     ?? throw new InvalidOperationException("Equipo no encontrado en tu liga.");

        // Límite de jugadores por equipo según la liga
        var max = equipo.Liga.MaxJugadoresPorEquipo;
        var registrados = await db.Jugadores.CountAsync(j => j.EquipoId == equipoId);
        if (registrados >= max)
            throw new InvalidOperationException(
                $"«{equipo.Nombre}» ya tiene el máximo de {max} jugadores ({equipo.Liga.Tipo.Etiqueta()}).");

        // Un jugador no puede estar en dos equipos de la misma liga
        var repetido = await db.Jugadores.Include(j => j.Equipo)
            .FirstOrDefaultAsync(j => j.LigaId == ligaId && j.Curp == curp);
        if (repetido is not null)
            throw new InvalidOperationException(
                $"Ese CURP ya está registrado en esta liga: {repetido.Nombre} ({repetido.Equipo.Nombre}). " +
                "Un jugador no puede estar en dos equipos de la misma liga.");

        db.Jugadores.Add(new Jugador
        {
            LigaId = ligaId,
            EquipoId = equipoId,
            Nombre = nombre,
            Numero = numero,
            Curp = curp
        });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Respaldo si dos registros llegaron al mismo tiempo: la base de datos lo impide.
            throw new InvalidOperationException("Ese CURP ya está registrado en esta liga.");
        }
    }

    public async Task DeleteJugadorAsync(int ligaId, int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        // Sus goles, sanciones y su acceso de usuario se borran en cascada.
        await db.Jugadores
            .Where(j => j.Id == id && j.Equipo.LigaId == ligaId)
            .ExecuteDeleteAsync();
    }

    // =====================================================================
    //  Partidos, resultados y goles  (administrador de liga)
    // =====================================================================

    public async Task AddPartidoAsync(int ligaId, int jornada, DateTime fecha, int localId, int visitanteId, string? lugar)
    {
        if (localId == 0 || visitanteId == 0) throw new InvalidOperationException("Elige equipo local y visitante.");
        if (localId == visitanteId) throw new InvalidOperationException("Local y visitante no pueden ser el mismo equipo.");
        if (jornada < 1) throw new InvalidOperationException("La jornada debe ser 1 o mayor.");

        await using var db = await factory.CreateDbContextAsync();
        var validos = await db.Equipos.CountAsync(e => e.LigaId == ligaId && (e.Id == localId || e.Id == visitanteId));
        if (validos != 2) throw new InvalidOperationException("Los equipos deben pertenecer a tu liga.");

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

    public async Task SetResultadoAsync(int ligaId, int partidoId, int? golesLocal, int? golesVisitante)
    {
        if ((golesLocal is null) != (golesVisitante is null))
            throw new InvalidOperationException("Captura ambos marcadores o deja ambos vacíos.");
        if (golesLocal < 0 || golesVisitante < 0)
            throw new InvalidOperationException("Los goles no pueden ser negativos.");

        await using var db = await factory.CreateDbContextAsync();
        var n = await db.Partidos
            .Where(p => p.Id == partidoId && p.LigaId == ligaId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.GolesLocal, golesLocal)
                .SetProperty(p => p.GolesVisitante, golesVisitante));
        if (n == 0) throw new InvalidOperationException("Partido no encontrado en tu liga.");
    }

    public async Task DeletePartidoAsync(int ligaId, int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Partidos.Where(p => p.Id == id && p.LigaId == ligaId).ExecuteDeleteAsync();
    }

    public async Task AddGolAsync(int ligaId, int partidoId, int jugadorId, int cantidad)
    {
        if (partidoId == 0) throw new InvalidOperationException("Elige un partido.");
        if (jugadorId == 0) throw new InvalidOperationException("Elige un jugador.");
        if (cantidad < 1) throw new InvalidOperationException("La cantidad de goles debe ser 1 o mayor.");

        await using var db = await factory.CreateDbContextAsync();
        var partido = await db.Partidos.FirstOrDefaultAsync(p => p.Id == partidoId && p.LigaId == ligaId)
            ?? throw new InvalidOperationException("Partido no encontrado en tu liga.");
        var jugador = await db.Jugadores.FirstOrDefaultAsync(j => j.Id == jugadorId)
            ?? throw new InvalidOperationException("Jugador no encontrado.");

        if (jugador.EquipoId != partido.LocalId && jugador.EquipoId != partido.VisitanteId)
            throw new InvalidOperationException("El jugador no pertenece a ninguno de los equipos del partido.");

        db.Goles.Add(new Gol { PartidoId = partidoId, JugadorId = jugadorId, Cantidad = cantidad });
        await db.SaveChangesAsync();
    }

    public async Task DeleteGolAsync(int ligaId, int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Goles.Where(g => g.Id == id && g.Partido.LigaId == ligaId).ExecuteDeleteAsync();
    }

    // =====================================================================
    //  Sanciones  (administrador de liga)
    // =====================================================================

    public async Task AddSancionAsync(int ligaId, int jugadorId, TipoSancion tipo, string motivo,
        DateTime fecha, int partidosSuspendido, int? partidoId)
    {
        motivo = motivo.Trim();
        if (jugadorId == 0) throw new InvalidOperationException("Elige un jugador.");
        if (motivo.Length == 0) throw new InvalidOperationException("El motivo es obligatorio.");
        if (motivo.Length > 300) throw new InvalidOperationException("El motivo es demasiado largo (máximo 300).");
        if (partidosSuspendido < 0) throw new InvalidOperationException("Los partidos de suspensión no pueden ser negativos.");

        if (tipo == TipoSancion.Amarilla) partidosSuspendido = 0;
        if (tipo == TipoSancion.Suspension && partidosSuspendido < 1)
            throw new InvalidOperationException("Indica cuántos partidos dura la suspensión (1 o más).");

        await using var db = await factory.CreateDbContextAsync();
        if (!await db.Jugadores.AnyAsync(j => j.Id == jugadorId && j.Equipo.LigaId == ligaId))
            throw new InvalidOperationException("Jugador no encontrado en tu liga.");
        if (partidoId is not null && !await db.Partidos.AnyAsync(p => p.Id == partidoId && p.LigaId == ligaId))
            throw new InvalidOperationException("Partido no encontrado en tu liga.");

        db.Sanciones.Add(new Sancion
        {
            JugadorId = jugadorId,
            PartidoId = partidoId,
            Tipo = tipo,
            Motivo = motivo,
            Fecha = fecha.Date,
            PartidosSuspendido = partidosSuspendido
        });
        await db.SaveChangesAsync();
    }

    public async Task DeleteSancionAsync(int ligaId, int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Sanciones.Where(s => s.Id == id && s.Jugador.Equipo.LigaId == ligaId).ExecuteDeleteAsync();
    }
}
