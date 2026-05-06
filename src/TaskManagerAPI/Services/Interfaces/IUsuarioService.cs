using TaskManagerAPI.DTOs.Usuarios;

namespace TaskManagerAPI.Services.Interfaces;

/// <summary>Contrato para el servicio de usuarios.</summary>
public interface IUsuarioService
{
    Task<UsuarioResponseDto> ObtenerPorIdAsync(int id);
    Task<IEnumerable<UsuarioResponseDto>> ObtenerTodosAsync();
    Task<UsuarioResponseDto> ActualizarAsync(int id, UsuarioUpdateDto dto, int usuarioIdActual, string rolActual);
}
