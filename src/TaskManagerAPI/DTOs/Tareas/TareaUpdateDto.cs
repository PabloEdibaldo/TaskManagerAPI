using System.ComponentModel.DataAnnotations;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.DTOs.Tareas;

/// <summary>Datos para actualizar una tarea existente.</summary>
public class TareaUpdateDto
{
    /// <example>Implementar endpoint de login (v2)</example>
    [MaxLength(200)]
    public string? Titulo { get; set; }

    public string? Descripcion { get; set; }

    public DateOnly? FechaVencimiento { get; set; }

    /// <summary>Nuevo estado: Pendiente | EnProgreso | Completada.</summary>
    /// <example>EnProgreso</example>
    public string? Estado { get; set; }

    /// <summary>Reasignación del usuario (solo Admin).</summary>
    public int? UsuarioId { get; set; }
}
