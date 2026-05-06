using TaskManagerAPI.DTOs.Usuarios;
using TaskManagerAPI.Repositories.Interfaces;
using TaskManagerAPI.Services.Interfaces;

namespace TaskManagerAPI.Services;

/// <summary>
/// Servicio para gestión de perfiles de usuario.
/// </summary>
public class UsuarioService : IUsuarioService
{
    private readonly IUsuarioRepository _usuarioRepo;
    private readonly ILogger<UsuarioService> _logger;

    public UsuarioService(IUsuarioRepository usuarioRepo, ILogger<UsuarioService> logger)
    {
        _usuarioRepo = usuarioRepo;
        _logger      = logger;
    }

    /// <inheritdoc />
    public async Task<UsuarioResponseDto> ObtenerPorIdAsync(int id)
    {
        var usuario = await _usuarioRepo.ObtenerPorIdAsync(id)
            ?? throw new KeyNotFoundException($"Usuario con Id={id} no encontrado.");
        return MapToDto(usuario);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<UsuarioResponseDto>> ObtenerTodosAsync()
    {
        var usuarios = await _usuarioRepo.ObtenerTodosAsync();
        return usuarios.Select(MapToDto);
    }

    /// <inheritdoc />
    public async Task<UsuarioResponseDto> ActualizarAsync(
        int id, UsuarioUpdateDto dto, int usuarioIdActual, string rolActual)
    {
        if (rolActual != "Admin" && id != usuarioIdActual)
            throw new UnauthorizedAccessException("Solo puedes modificar tu propio perfil.");

        var usuario = await _usuarioRepo.ObtenerPorIdAsync(id)
            ?? throw new KeyNotFoundException($"Usuario con Id={id} no encontrado.");

        if (dto.Nombre is not null)
            usuario.Nombre = dto.Nombre.Trim();

        if (dto.NuevaPassword is not null)
            usuario.Password = BCrypt.Net.BCrypt.HashPassword(dto.NuevaPassword, workFactor: 12);

        await _usuarioRepo.ActualizarAsync(usuario);
        _logger.LogInformation("Perfil del usuario {Id} actualizado.", id);

        return MapToDto(usuario);
    }

    private static UsuarioResponseDto MapToDto(Models.Usuario u) => new()
    {
        Id            = u.Id,
        Nombre        = u.Nombre,
        Email         = u.Email,
        Rol           = u.Rol,
        Activo        = u.Activo,
        FechaCreacion = u.FechaCreacion
    };
}
