using TaskManagerAPI.Models;

namespace TaskManagerAPI.Repositories.Interfaces;

/// <summary>Contrato para operaciones de persistencia de Usuarios.</summary>
public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerPorIdAsync(int id);
    Task<Usuario?> ObtenerPorEmailAsync(string email);
    Task<IEnumerable<Usuario>> ObtenerTodosAsync();
    Task<Usuario> CrearAsync(Usuario usuario);
    Task<Usuario> ActualizarAsync(Usuario usuario);
    Task<bool> ExisteEmailAsync(string email, int? excluirId = null);
}
