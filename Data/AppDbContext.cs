using LigasFutbol.Models;
using Microsoft.EntityFrameworkCore;

namespace LigasFutbol.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Liga> Ligas => Set<Liga>();
    public DbSet<Equipo> Equipos => Set<Equipo>();
    public DbSet<Jugador> Jugadores => Set<Jugador>();
    public DbSet<Partido> Partidos => Set<Partido>();
    public DbSet<Gol> Goles => Set<Gol>();
    public DbSet<Sancion> Sanciones => Set<Sancion>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Partido>()
            .HasOne(p => p.Local).WithMany()
            .HasForeignKey(p => p.LocalId)
            .OnDelete(DeleteBehavior.Restrict);

        mb.Entity<Partido>()
            .HasOne(p => p.Visitante).WithMany()
            .HasForeignKey(p => p.VisitanteId)
            .OnDelete(DeleteBehavior.Restrict);

        mb.Entity<Equipo>()
            .HasIndex(e => new { e.LigaId, e.Nombre })
            .IsUnique();

        mb.Entity<Liga>()
            .Property(l => l.Tipo)
            .HasConversion<string>();

        // Un mismo CURP no puede repetirse dentro de la misma liga, ni siquiera en otro equipo.
        mb.Entity<Jugador>()
            .HasIndex(j => new { j.LigaId, j.Curp })
            .IsUnique();

        mb.Entity<Sancion>(s =>
        {
            s.Property(x => x.Tipo).HasConversion<string>();
            s.HasOne(x => x.Jugador).WithMany()
                .HasForeignKey(x => x.JugadorId)
                .OnDelete(DeleteBehavior.Cascade);
            // Si se borra el partido, la sanción se conserva sin partido asociado.
            s.HasOne(x => x.Partido).WithMany()
                .HasForeignKey(x => x.PartidoId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        mb.Entity<Usuario>(u =>
        {
            u.HasIndex(x => x.NombreUsuario).IsUnique();
            u.HasIndex(x => x.JugadorId).IsUnique(); // un jugador, un solo acceso
            // Al borrar la liga o el jugador, su usuario se borra con ellos.
            u.HasOne(x => x.Liga).WithMany()
                .HasForeignKey(x => x.LigaId)
                .OnDelete(DeleteBehavior.Cascade);
            u.HasOne(x => x.Jugador).WithMany()
                .HasForeignKey(x => x.JugadorId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
