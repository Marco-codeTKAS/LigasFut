namespace LigasFutbol.Models;

public class Liga
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Temporada { get; set; } = "";
    public string? Categoria { get; set; }

    public List<Equipo> Equipos { get; set; } = new();
    public List<Partido> Partidos { get; set; } = new();
}

public class Equipo
{
    public int Id { get; set; }
    public int LigaId { get; set; }
    public Liga Liga { get; set; } = null!;
    public string Nombre { get; set; } = "";

    public List<Jugador> Jugadores { get; set; } = new();
}

public class Jugador
{
    public int Id { get; set; }
    public int EquipoId { get; set; }
    public Equipo Equipo { get; set; } = null!;
    public string Nombre { get; set; } = "";
    public int? Numero { get; set; }
}

public class Partido
{
    public int Id { get; set; }
    public int LigaId { get; set; }
    public Liga Liga { get; set; } = null!;

    public int Jornada { get; set; }
    public DateTime Fecha { get; set; }
    public string? Lugar { get; set; }

    public int LocalId { get; set; }
    public Equipo Local { get; set; } = null!;
    public int VisitanteId { get; set; }
    public Equipo Visitante { get; set; } = null!;

    // null = partido aún no jugado
    public int? GolesLocal { get; set; }
    public int? GolesVisitante { get; set; }

    public List<Gol> Goles { get; set; } = new();
}

/// <summary>Goles de un jugador en un partido (Cantidad permite varios goles en una sola fila).</summary>
public class Gol
{
    public int Id { get; set; }
    public int PartidoId { get; set; }
    public Partido Partido { get; set; } = null!;
    public int JugadorId { get; set; }
    public Jugador Jugador { get; set; } = null!;
    public int Cantidad { get; set; } = 1;
}
