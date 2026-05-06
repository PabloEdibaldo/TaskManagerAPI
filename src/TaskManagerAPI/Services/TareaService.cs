using TaskManagerAPI.DTOs.Tareas;
using TaskManagerAPI.Models;
using TaskManagerAPI.Repositories.Interfaces;
using TaskManagerAPI.Services.Interfaces;

namespace TaskManagerAPI.Services;

/// <summary>
/// Servicio de negocio para la gestión de tareas.
/// Aplica reglas de autorización (un User solo puede ver/editar sus propias tareas).
/// </summary>
public class TareaService : ITareaService
{
    private readonly ITareaRepository    _tareaRepo;
    private readonly IUsuarioRepository  _usuarioRepo;
    private readonly ILogger<TareaService> _logger;

    public TareaService(
        ITareaRepository tareaRepo,
        IUsuarioRepository usuarioRepo,
        ILogger<TareaService> logger)
    {
        _tareaRepo   = tareaRepo;
        _usuarioRepo = usuarioRepo;
        _logger      = logger;
    }

    /// <inheritdoc />
    public async Task<PagedResult<TareaResponseDto>> ObtenerPorFiltrosAsync(
        TareaFiltrosDto filtros, int usuarioIdActual, string rolActual)
    {
        // Un usuario normal solo puede ver sus propias tareas
        if (rolActual != "Admin")
            filtros.UsuarioId = usuarioIdActual;

        // Limitar página máxima
        if (filtros.TamanoPag > 100) filtros.TamanoPag = 100;

        var (tareas, total) = await _tareaRepo.ObtenerPorFiltrosSpAsync(filtros);
        return new PagedResult<TareaResponseDto>(tareas, total, filtros.Pagina, filtros.TamanoPag);
    }

    /// <inheritdoc />
    public async Task<TareaResponseDto> ObtenerPorIdAsync(int id, int usuarioIdActual, string rolActual)
    {
        var tarea = await _tareaRepo.ObtenerPorIdAsync(id)
            ?? throw new KeyNotFoundException($"Tarea con Id={id} no encontrada.");

        if (rolActual != "Admin" && tarea.UsuarioId != usuarioIdActual)
            throw new UnauthorizedAccessException("No tienes permiso para ver esta tarea.");

        return MapToDto(tarea);
    }

    /// <inheritdoc />
    public async Task<TareaResponseDto> CrearAsync(TareaCreateDto dto, int usuarioIdActual, string rolActual)
    {
        int targetUsuarioId;

        if (dto.UsuarioId.HasValue && rolActual == "Admin")
        {
            // Admin puede asignar a otro usuario
            var usuarioExiste = await _usuarioRepo.ObtenerPorIdAsync(dto.UsuarioId.Value)
                ?? throw new KeyNotFoundException($"Usuario con Id={dto.UsuarioId.Value} no encontrado.");
            targetUsuarioId = usuarioExiste.Id;
        }
        else
        {
            // User solo puede asignarse a sí mismo
            targetUsuarioId = usuarioIdActual;
        }

        var tarea = new Tarea
        {
            Titulo           = dto.Titulo.Trim(),
            Descripcion      = dto.Descripcion?.Trim(),
            FechaVencimiento = dto.FechaVencimiento,
            Estado           = EstadoTarea.Pendiente,
            UsuarioId        = targetUsuarioId
        };

        var creada = await _tareaRepo.CrearAsync(tarea);
        _logger.LogInformation("Tarea {Id} '{Titulo}' creada para usuario {UsuarioId}.", creada.Id, creada.Titulo, creada.UsuarioId);

        // Recargar con navegación
        return (await ObtenerPorIdAsync(creada.Id, usuarioIdActual, rolActual));
    }

    /// <inheritdoc />
    public async Task<TareaResponseDto> ActualizarAsync(int id, TareaUpdateDto dto, int usuarioIdActual, string rolActual)
    {
        var tarea = await _tareaRepo.ObtenerPorIdAsync(id)
            ?? throw new KeyNotFoundException($"Tarea con Id={id} no encontrada.");

        if (rolActual != "Admin" && tarea.UsuarioId != usuarioIdActual)
            throw new UnauthorizedAccessException("No tienes permiso para modificar esta tarea.");

        // Validar estado si se proporciona
        if (dto.Estado is not null && !EstadoTarea.Validos.Contains(dto.Estado))
            throw new ArgumentException($"Estado inválido. Valores permitidos: {string.Join(", ", EstadoTarea.Validos)}");

        // Reasignación solo para Admin
        if (dto.UsuarioId.HasValue)
        {
            if (rolActual != "Admin")
                throw new UnauthorizedAccessException("Solo Admin puede reasignar tareas.");

            _ = await _usuarioRepo.ObtenerPorIdAsync(dto.UsuarioId.Value)
                ?? throw new KeyNotFoundException($"Usuario con Id={dto.UsuarioId.Value} no encontrado.");

            tarea.UsuarioId = dto.UsuarioId.Value;
        }

        if (dto.Titulo     is not null) tarea.Titulo           = dto.Titulo.Trim();
        if (dto.Descripcion is not null) tarea.Descripcion     = dto.Descripcion.Trim();
        if (dto.FechaVencimiento.HasValue) tarea.FechaVencimiento = dto.FechaVencimiento;
        if (dto.Estado     is not null) tarea.Estado           = dto.Estado;

        await _tareaRepo.ActualizarAsync(tarea);
        _logger.LogInformation("Tarea {Id} actualizada por usuario {UsuarioId}.", id, usuarioIdActual);

        return await ObtenerPorIdAsync(id, usuarioIdActual, "Admin"); // usar Admin para no rebloquear
    }

    /// <inheritdoc />
    public async Task EliminarAsync(int id)
    {
        var tarea = await _tareaRepo.ObtenerPorIdAsync(id)
            ?? throw new KeyNotFoundException($"Tarea con Id={id} no encontrada.");

        await _tareaRepo.EliminarAsync(tarea);
        _logger.LogInformation("Tarea {Id} eliminada.", id);
    }

    // -------------------------------------------------------
    // Helpers privados
    // -------------------------------------------------------
    private static TareaResponseDto MapToDto(Tarea t) => new()
    {
        Id                 = t.Id,
        Titulo             = t.Titulo,
        Descripcion        = t.Descripcion,
        FechaVencimiento   = t.FechaVencimiento,
        Estado             = t.Estado,
        UsuarioId          = t.UsuarioId,
        UsuarioNombre      = t.Usuario?.Nombre ?? string.Empty,
        UsuarioEmail       = t.Usuario?.Email  ?? string.Empty,
        FechaCreacion      = t.FechaCreacion,
        FechaActualizacion = t.FechaActualizacion
    };
}
