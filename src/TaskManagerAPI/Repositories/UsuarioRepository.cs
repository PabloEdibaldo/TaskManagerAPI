using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.Models;
using TaskManagerAPI.Repositories.Interfaces;

namespace TaskManagerAPI.Repositories;

/// <summary>
/// Implementación del repositorio de usuarios usando Entity Framework Core.
/// </summary>
public class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _context;

    public UsuarioRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<Usuario?> ObtenerPorIdAsync(int id) =>
        await _context.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id && u.Activo);

    /// <inheritdoc />
    public async Task<Usuario?> ObtenerPorEmailAsync(string email) =>
        await _context.Usuarios
            .FirstOrDefaultAsync(u => u.Email == email.ToLower() && u.Activo);

    /// <inheritdoc />
    public async Task<IEnumerable<Usuario>> ObtenerTodosAsync() =>
        await _context.Usuarios
            .AsNoTracking()
            .Where(u => u.Activo)
            .OrderBy(u => u.Nombre)
            .ToListAsync();

    /// <inheritdoc />
    public async Task<Usuario> CrearAsync(Usuario usuario)
    {
        usuario.Email = usuario.Email.ToLower();
        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync();
        return usuario;
    }

    /// <inheritdoc />
    public async Task<Usuario> ActualizarAsync(Usuario usuario)
    {
        usuario.FechaActualizacion = DateTime.UtcNow;
        _context.Usuarios.Update(usuario);
        await _context.SaveChangesAsync();
        return usuario;
    }

    /// <inheritdoc />
    public async Task<bool> ExisteEmailAsync(string email, int? excluirId = null) =>
        await _context.Usuarios.AnyAsync(u =>
            u.Email == email.ToLower() &&
            u.Activo &&
            (excluirId == null || u.Id != excluirId));
}
