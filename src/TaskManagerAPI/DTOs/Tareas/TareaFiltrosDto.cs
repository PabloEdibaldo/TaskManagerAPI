namespace TaskManagerAPI.DTOs.Tareas;

/// <summary>Filtros para el listado paginado de tareas.</summary>
public class TareaFiltrosDto
{
    /// <summary>Filtrar por ID de usuario (solo Admin puede usar este filtro).</summary>
    public int? UsuarioId { get; set; }

    /// <summary>Filtrar por estado: Pendiente | EnProgreso | Completada.</summary>
    public string? Estado { get; set; }

    /// <summary>Número de página (1-based). Default: 1.</summary>
    public int Pagina { get; set; } = 1;

    /// <summary>Registros por página. Default: 10, Máx: 100.</summary>
    public int TamanoPag { get; set; } = 10;
}
