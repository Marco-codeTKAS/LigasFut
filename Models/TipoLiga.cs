namespace LigasFutbol.Models;

public enum TipoLiga
{
    Futbol5,
    Futbol7,
    Futbol11,
    Futsal
}

public static class TipoLigaExtensions
{
    public static string Etiqueta(this TipoLiga t) => t switch
    {
        TipoLiga.Futbol5 => "Fútbol 5",
        TipoLiga.Futbol7 => "Fútbol 7",
        TipoLiga.Futbol11 => "Fútbol 11",
        TipoLiga.Futsal => "Futsal",
        _ => t.ToString()
    };

    /// <summary>Jugadores de un equipo en la cancha al mismo tiempo.</summary>
    public static int JugadoresEnCancha(this TipoLiga t) => t switch
    {
        TipoLiga.Futbol5 => 5,
        TipoLiga.Futbol7 => 7,
        TipoLiga.Futbol11 => 11,
        TipoLiga.Futsal => 5,
        _ => 5
    };

    /// <summary>Valor que se propone al crear la liga; el administrador del sistema puede cambiarlo.</summary>
    public static int MaximoSugerido(this TipoLiga t) => t switch
    {
        TipoLiga.Futbol5 => 10,
        TipoLiga.Futbol7 => 14,
        TipoLiga.Futbol11 => 25,
        TipoLiga.Futsal => 14,
        _ => 14
    };
}
