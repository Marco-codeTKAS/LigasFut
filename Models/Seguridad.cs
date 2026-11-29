namespace LigasFutbol.Models;

/// <summary>Los tres roles de la aplicación.</summary>
public static class Roles
{
    /// <summary>Administrador del sistema: da de alta ligas y crea a sus administradores. Se define en appsettings (Admin:Usuario / Admin:Password).</summary>
    public const string Sistema = "sistema";

    /// <summary>Administrador de UNA liga: equipos, jugadores, calendario, resultados y sanciones de su liga.</summary>
    public const string AdminLiga = "adminliga";

    /// <summary>Jugador: consulta lo de su equipo, la tabla y sus sanciones.</summary>
    public const string Jugador = "jugador";

    public const string SistemaOAdminLiga = Sistema + "," + AdminLiga;
}

/// <summary>Usuario guardado en la base de datos (administradores de liga y jugadores).</summary>
public class Usuario
{
    public int Id { get; set; }

    /// <summary>Siempre en minúsculas.</summary>
    public string NombreUsuario { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    /// <summary>Uno de <see cref="Roles"/>: adminliga o jugador.</summary>
    public string Rol { get; set; } = "";

    /// <summary>Solo para administradores de liga.</summary>
    public int? LigaId { get; set; }
    public Liga? Liga { get; set; }

    /// <summary>Solo para usuarios jugador: la ficha de jugador a la que pertenece.</summary>
    public int? JugadorId { get; set; }
    public Jugador? Jugador { get; set; }
}
