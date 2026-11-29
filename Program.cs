using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using LigasFutbol.Components;
using LigasFutbol.Data;
using LigasFutbol.Models;
using LigasFutbol.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// --- Seguridad del administrador del sistema: no arrancar en producción con la contraseña de ejemplo ---
if (!builder.Environment.IsDevelopment() &&
    (string.IsNullOrWhiteSpace(builder.Configuration["Admin:Password"]) ||
     builder.Configuration["Admin:Password"] == "CAMBIAME"))
{
    throw new InvalidOperationException(
        "Configura Admin:Password (appsettings.json o variable de entorno Admin__Password) antes de publicar.");
}

// --- Base de datos SQLite (un solo archivo) ---
var dbPath = builder.Configuration["Database:Path"]
             ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "ligas.db");
Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
builder.Services.AddDbContextFactory<AppDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));
builder.Services.AddScoped<LigaService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<SesionActual>();

// --- Blazor ---
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// --- Autenticación (cookie) ---
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/login";
        o.Cookie.Name = "ligas_sesion";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;

        // Si un usuario (administrador de liga o jugador) fue borrado, su sesión deja de valer.
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var rol = ctx.Principal?.FindFirst(ClaimTypes.Role)?.Value;
            if (rol == Roles.Sistema) return; // viene de appsettings, no de la base de datos

            var ok = rol is not null
                     && int.TryParse(ctx.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id)
                     && await ctx.HttpContext.RequestServices
                         .GetRequiredService<UsuarioService>()
                         .ExisteAsync(id, rol);

            if (!ok)
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// --- Límite de intentos de login: 5 por minuto por IP ---
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// Crea la base de datos la primera vez
using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
    await using var db = await factory.CreateDbContextAsync();
    await db.Database.EnsureCreatedAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

static bool Igual(string a, string b) =>
    CryptographicOperations.FixedTimeEquals(
        SHA256.HashData(Encoding.UTF8.GetBytes(a)),
        SHA256.HashData(Encoding.UTF8.GetBytes(b)));

app.MapPost("/auth/login", async (HttpContext ctx, IConfiguration cfg, UsuarioService usuarios) =>
{
    var form = await ctx.Request.ReadFormAsync();
    var usuario = form["usuario"].ToString().Trim();
    var password = form["password"].ToString();

    var cfgUsuario = cfg["Admin:Usuario"] ?? "admin";
    var cfgPassword = cfg["Admin:Password"] ?? "";

    List<Claim>? claims = null;
    var destino = "/admin";

    // '&' (no '&&') para no revelar por tiempo cuál de los dos falló
    if (Igual(usuario, cfgUsuario) & Igual(password, cfgPassword) & (cfgPassword.Length > 0))
    {
        // Administrador del sistema (definido en appsettings)
        claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, cfgUsuario),
            new Claim(ClaimTypes.Role, Roles.Sistema)
        };
    }
    else
    {
        // Administrador de liga o jugador (base de datos)
        var u = await usuarios.ValidarAsync(usuario, password);
        if (u is not null)
        {
            claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()),
                new Claim(ClaimTypes.Name, u.NombreUsuario),
                new Claim(ClaimTypes.Role, u.Rol)
            };
            if (u.Rol == Roles.AdminLiga && u.LigaId is int ligaId)
                claims.Add(new Claim("ligaId", ligaId.ToString()));
            if (u.Rol == Roles.Jugador && u.JugadorId is int jugadorId)
            {
                claims.Add(new Claim("jugadorId", jugadorId.ToString()));
                destino = "/mi-equipo";
            }
        }
    }

    if (claims is null) return Results.Redirect("/login?error=1");

    var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad));
    return Results.Redirect(destino);
}).DisableAntiforgery().RequireRateLimiting("login");

app.MapPost("/auth/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
}).DisableAntiforgery();

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
