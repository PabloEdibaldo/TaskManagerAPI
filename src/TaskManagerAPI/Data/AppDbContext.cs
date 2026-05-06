using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Data;

/// <summary>
/// Contexto principal de Entity Framework Core.
/// Mapea las entidades del dominio a las tablas MySQL correspondientes.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Tarea>   Tareas   => Set<Tarea>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- Usuario ---
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Rol).HasDefaultValue("User");
            entity.Property(u => u.Activo).HasDefaultValue(true);
            entity.Property(u => u.FechaCreacion).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        // --- Tarea ---
        modelBuilder.Entity<Tarea>(entity =>
        {
            entity.Property(t => t.Estado).HasDefaultValue("Pendiente");
            entity.Property(t => t.FechaCreacion).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(t => t.Usuario)
                  .WithMany(u => u.Tareas)
                  .HasForeignKey(t => t.UsuarioId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(t => t.UsuarioId);
            entity.HasIndex(t => t.Estado);
        });
    }
}
