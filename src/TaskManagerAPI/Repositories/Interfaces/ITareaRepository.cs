using TaskManagerAPI.DTOs.Tareas;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Repositories.Interfaces;

/// <summary>Contrato para operaciones de persistencia de Tareas.</summary>
public interface ITareaRepository
{
    Task<Tarea?> ObtenerPorIdAsync(int id);
    Task<(IEnumerable<TareaResponseDto> Tareas, int Total)> ObtenerPorFiltrosSpAsync(TareaFiltrosDto filtros);
    Task<Tarea> CrearAsync(Tarea tarea);
    Task<Tarea> ActualizarAsync(Tarea tarea);
    Task EliminarAsync(Tarea tarea);
    Task<bool> ExisteAsync(int id);
}
