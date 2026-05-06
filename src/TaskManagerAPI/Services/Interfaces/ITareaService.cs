using TaskManagerAPI.DTOs.Tareas;

namespace TaskManagerAPI.Services.Interfaces;

/// <summary>Contrato para el servicio de tareas.</summary>
public interface ITareaService
{
    Task<PagedResult<TareaResponseDto>> ObtenerPorFiltrosAsync(TareaFiltrosDto filtros, int usuarioIdActual, string rolActual);
    Task<TareaResponseDto> ObtenerPorIdAsync(int id, int usuarioIdActual, string rolActual);
    Task<TareaResponseDto> CrearAsync(TareaCreateDto dto, int usuarioIdActual, string rolActual);
    Task<TareaResponseDto> ActualizarAsync(int id, TareaUpdateDto dto, int usuarioIdActual, string rolActual);
    Task EliminarAsync(int id);
}

/// <summary>Resultado paginado genérico.</summary>
public record PagedResult<T>(IEnumerable<T> Items, int Total, int Pagina, int TamanoPag);
