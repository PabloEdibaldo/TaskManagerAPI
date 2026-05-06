using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskManagerAPI.Models;

/// <summary>
/// Entidad de dominio: Tarea asignada a un usuario.
/// </summary>
[Table("Tareas")]
public class Tarea
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Titulo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public DateOnly? FechaVencimiento { get; set; }

    /// <summary>Estado: "Pendiente" | "EnProgreso" | "Completada".</summary>
    [Required]
    [MaxLength(30)]
    public string Estado { get; set; } = EstadoTarea.Pendiente;

    [Required]
    public int UsuarioId { get; set; }

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public DateTime? FechaActualizacion { get; set; }

    // Navegación
    [ForeignKey(nameof(UsuarioId))]
    public Usuario? Usuario { get; set; }
}

/// <summary>Constantes para los estados posibles de una Tarea.</summary>
public static class EstadoTarea
{
    public const string Pendiente   = "Pendiente";
    public const string EnProgreso  = "EnProgreso";
    public const string Completada  = "Completada";

    public static readonly IReadOnlyList<string> Validos =
        new[] { Pendiente, EnProgreso, Completada };
}
