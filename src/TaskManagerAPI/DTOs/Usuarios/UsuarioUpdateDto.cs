using System.ComponentModel.DataAnnotations;

namespace TaskManagerAPI.DTOs.Usuarios;

/// <summary>Datos para actualizar el perfil propio del usuario.</summary>
public class UsuarioUpdateDto
{
    /// <example>Juan Alberto Pérez</example>
    [MaxLength(100)]
    public string? Nombre { get; set; }

    /// <summary>Nueva contraseña (opcional). Debe cumplir política de seguridad.</summary>
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[\W_]).{8,}$",
        ErrorMessage = "La contraseña debe contener mayúsculas, minúsculas, número y carácter especial.")]
    public string? NuevaPassword { get; set; }
}
