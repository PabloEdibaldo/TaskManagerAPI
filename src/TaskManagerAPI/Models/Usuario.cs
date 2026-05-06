using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TaskManagerAPI.Models;

/// <summary>
/// Entidad de dominio: Usuario del sistema.
/// </summary>
[Table("Usuarios")]
public class Usuario
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>Hash BCrypt de la contraseña.</summary>
    [Required]
    [MaxLength(255)]
    public string Password { get; set; } = string.Empty;

    /// <summary>Rol del usuario: "Admin" | "User".</summary>
    [Required]
    [MaxLength(20)]
    public string Rol { get; set; } = "User";

    public bool Activo { get; set; } = true;

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public DateTime? FechaActualizacion { get; set; }

    // Navegación
    public ICollection<Tarea> Tareas { get; set; } = new List<Tarea>();
}
