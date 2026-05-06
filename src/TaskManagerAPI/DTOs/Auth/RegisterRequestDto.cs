using System.ComponentModel.DataAnnotations;

namespace TaskManagerAPI.DTOs.Auth;

/// <summary>Datos necesarios para registrar un nuevo usuario.</summary>
public class RegisterRequestDto
{
    /// <example>Juan Pérez</example>
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [MaxLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    /// <example>juan@taskmanager.com</example>
    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "Formato de email inválido.")]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    /// <example>User123!</example>
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[\W_]).{8,}$",
        ErrorMessage = "La contraseña debe contener mayúsculas, minúsculas, número y carácter especial.")]
    public string Password { get; set; } = string.Empty;
}
