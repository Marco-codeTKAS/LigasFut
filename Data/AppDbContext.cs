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
    }
}
