using System.Security.Claims;
using LigasFutbol.Models;
using Microsoft.AspNetCore.Components.Authorization;

namespace LigasFutbol.Services;

/// <summary>
/// Datos de la sesión actual. La liga o el jugador SIEMPRE se toman de la cookie de sesión,
/// nunca de la URL ni de un formulario, para que un administrador no pueda tocar otra liga.
/// </summary>
public class SesionActual(AuthenticationStateProvider auth)
{
    async Task<ClaimsPrincipal> UsuarioAsync() => (await auth.GetAuthenticationStateAsync()).User;

    /// <summary>Id de la liga del administrador de liga con sesión iniciada.</summary>
    public async Task<int> LigaIdAsync()
    {
        var u = await UsuarioAsync();
        if (u.IsInRole(Roles.AdminLiga) && int.TryParse(u.FindFirst("ligaId")?.Value, out var id))
            return id;
        throw new UnauthorizedAccessException("Solo el administrador de una liga puede hacer esto.");
    }

    /// <summary>Id de la ficha de jugador del usuario jugador con sesión iniciada.</summary>
    public async Task<int> JugadorIdAsync()
    {
        var u = await UsuarioAsync();
        if (u.IsInRole(Roles.Jugador) && int.TryParse(u.FindFirst("jugadorId")?.Value, out var id))
            return id;
        throw new UnauthorizedAccessException("Solo un jugador puede ver esta información.");
    }
}
