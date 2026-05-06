using System.ComponentModel.DataAnnotations;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.DTOs.Tareas;

/// <summary>Datos para crear una nueva tarea.</summary>
public class TareaCreateDto
{
    /// <example>Implementar endpoint de login</example>
    [Required(ErrorMessage = "El título es obligatorio.")]
    [MaxLength(200, ErrorMessage = "El título no puede superar 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    /// <example>Crear el endpoint POST /api/auth/login con JWT.</example>
    public string? Descripcion { get; set; }

    /// <example>2026-12-31</example>
    public DateOnly? FechaVencimiento { get; set; }

    /// <summary>ID del usuario al que se asigna la tarea (solo Admin puede asignar a otros).</summary>
    /// <example>2</example>
    public int? UsuarioId { get; set; }
}
