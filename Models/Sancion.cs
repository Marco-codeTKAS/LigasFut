namespace LigasFutbol.Models;

public enum TipoSancion
{
    Amarilla,
    Roja,
    Suspension
}

public static class TipoSancionExtensions
{
    public static string Etiqueta(this TipoSancion t) => t switch
    {
        TipoSancion.Amarilla => "Tarjeta amarilla",
        TipoSancion.Roja => "Tarjeta roja",
        TipoSancion.Suspension => "Suspensión",
        _ => t.ToString()
    };
}

public class Sancion
{
    public int Id { get; set; }

    public int JugadorId { get; set; }
    public Jugador Jugador { get; set; } = null!;

    /// <summary>Partido en el que ocurrió (opcional).</summary>
    public int? PartidoId { get; set; }
    public Partido? Partido { get; set; }

    public TipoSancion Tipo { get; set; }
    public string Motivo { get; set; } = "";
    public DateTime Fecha { get; set; }

    /// <summary>Partidos de suspensión (0 si no aplica).</summary>
    public int PartidosSuspendido { get; set; }
}
