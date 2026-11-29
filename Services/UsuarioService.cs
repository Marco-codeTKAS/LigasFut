using System.Linq.Expressions;
using LigasFutbol.Data;
using LigasFutbol.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LigasFutbol.Services;

public class UsuarioService(IDbContextFactory<AppDbContext> factory, IConfiguration cfg)
{
    static readonly PasswordHasher<Usuario> Hasher = new();

    // Para gastar el mismo tiempo cuando el usuario no existe y no revelar qué usuarios hay.
    static readonly string HashFalso = Hasher.HashPassword(new Usuario(), "no-existe-este-usuario");

    public static string Normalizar(string? s) => (s ?? "").Trim().ToLowerInvariant();

    // ---------- Inicio de sesión ----------

    public async Task<Usuario?> ValidarAsync(string usuario, string password)
    {
        var nombre = Normalizar(usuario);
        await using var db = await factory.CreateDbContextAsync();
        var u = await db.Usuarios.FirstOrDefaultAsync(x => x.NombreUsuario == nombre);

        if (u is null)
        {
            Hasher.VerifyHashedPassword(new Usuario(), HashFalso, password);
            return null;
        }

        var r = Hasher.VerifyHashedPassword(u, u.PasswordHash, password);
        if (r == PasswordVerificationResult.Failed) return null;

        if (r == PasswordVerificationResult.SuccessRehashNeeded)
        {
            u.PasswordHash = Hasher.HashPassword(u, password);
            await db.SaveChangesAsync();
        }
        return u;
    }

    /// <summary>¿Sigue existiendo el usuario con ese rol? Se usa para cerrar sesiones de usuarios borrados.</summary>
    public async Task<bool> ExisteAsync(int id, string rol)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Usuarios.AnyAsync(u => u.Id == id && u.Rol == rol);
    }

    // ---------- Administradores de liga (los gestiona el administrador del sistema) ----------

    public async Task<List<Usuario>> GetAdminsLigaAsync(int ligaId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Usuarios
            .Where(u => u.Rol == Roles.AdminLiga && u.LigaId == ligaId)
            .OrderBy(u => u.NombreUsuario)
            .ToListAsync();
    }

    public async Task CrearAdminLigaAsync(int ligaId, string usuario, string password)
    {
        await using var db = await factory.CreateDbContextAsync();
        if (!await db.Ligas.AnyAsync(l => l.Id == ligaId))
            throw new InvalidOperationException("Elige una liga.");

        var nombre = Normalizar(usuario);
        await ValidarNuevoAsync(db, nombre, password);

        var u = new Usuario { NombreUsuario = nombre, Rol = Roles.AdminLiga, LigaId = ligaId };
        u.PasswordHash = Hasher.HashPassword(u, password);
        db.Usuarios.Add(u);
        await db.SaveChangesAsync();
    }

    public Task CambiarPasswordAdminLigaAsync(int usuarioId, string nuevaPassword) =>
        CambiarPasswordAsync(u => u.Id == usuarioId && u.Rol == Roles.AdminLiga, nuevaPassword);

    public async Task EliminarAdminLigaAsync(int usuarioId)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Usuarios.Where(u => u.Id == usuarioId && u.Rol == Roles.AdminLiga).ExecuteDeleteAsync();
    }

    // ---------- Accesos de jugadores (los gestiona el administrador de la liga) ----------

    public async Task<List<Usuario>> GetAccesosJugadoresAsync(int ligaId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Usuarios
            .Where(u => u.Rol == Roles.Jugador && u.Jugador!.Equipo.LigaId == ligaId)
            .ToListAsync();
    }

    public async Task CrearAccesoJugadorAsync(int ligaId, int jugadorId, string usuario, string password)
    {
        await using var db = await factory.CreateDbContextAsync();

        // El jugador debe ser de la liga del administrador que lo pide.
        if (!await db.Jugadores.AnyAsync(j => j.Id == jugadorId && j.Equipo.LigaId == ligaId))
            throw new InvalidOperationException("Jugador no encontrado en tu liga.");
        if (await db.Usuarios.AnyAsync(u => u.JugadorId == jugadorId))
            throw new InvalidOperationException("Este jugador ya tiene un acceso.");

        var nombre = Normalizar(usuario);
        await ValidarNuevoAsync(db, nombre, password);

        var u = new Usuario { NombreUsuario = nombre, Rol = Roles.Jugador, JugadorId = jugadorId };
        u.PasswordHash = Hasher.HashPassword(u, password);
        db.Usuarios.Add(u);
        await db.SaveChangesAsync();
    }

    public Task CambiarPasswordJugadorAsync(int ligaId, int usuarioId, string nuevaPassword) =>
        CambiarPasswordAsync(
            u => u.Id == usuarioId && u.Rol == Roles.Jugador && u.Jugador!.Equipo.LigaId == ligaId,
            nuevaPassword);

    public async Task EliminarAccesoJugadorAsync(int ligaId, int usuarioId)
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Usuarios
            .Where(u => u.Id == usuarioId && u.Rol == Roles.Jugador && u.Jugador!.Equipo.LigaId == ligaId)
            .ExecuteDeleteAsync();
    }

    // ---------- Internos ----------

    async Task CambiarPasswordAsync(Expression<Func<Usuario, bool>> filtro, string nuevaPassword)
    {
        ValidarPassword(nuevaPassword);
        await using var db = await factory.CreateDbContextAsync();
        var u = await db.Usuarios.Where(filtro).FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("Usuario no encontrado.");
        u.PasswordHash = Hasher.HashPassword(u, nuevaPassword);
        await db.SaveChangesAsync();
    }

    async Task ValidarNuevoAsync(AppDbContext db, string nombre, string password)
    {
        if (nombre.Length < 3 || nombre.Length > 50)
            throw new InvalidOperationException("El usuario debe tener entre 3 y 50 caracteres.");
        if (nombre.Any(char.IsWhiteSpace))
            throw new InvalidOperationException("El usuario no puede llevar espacios.");
        if (nombre == Normalizar(cfg["Admin:Usuario"] ?? "admin"))
            throw new InvalidOperationException("Ese nombre de usuario no está disponible.");

        ValidarPassword(password);

        if (await db.Usuarios.AnyAsync(u => u.NombreUsuario == nombre))
            throw new InvalidOperationException("Ya existe un usuario con ese nombre.");
    }

    static void ValidarPassword(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
            throw new InvalidOperationException("La contraseña debe tener al menos 8 caracteres.");
        if (password.Length > 128)
            throw new InvalidOperationException("La contraseña es demasiado larga (máximo 128).");
    }
}
