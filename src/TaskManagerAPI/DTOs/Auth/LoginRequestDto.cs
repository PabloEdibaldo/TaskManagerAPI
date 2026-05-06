using System.ComponentModel.DataAnnotations;

namespace TaskManagerAPI.DTOs.Auth;

/// <summary>Datos necesarios para el inicio de sesión.</summary>
public class LoginRequestDto
{
    /// <example>admin@taskmanager.com</example>
    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "Formato de email inválido.")]
    public string Email { get; set; } = string.Empty;

    /// <example>Admin123!</example>
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
    public string Password { get; set; } = string.Empty;
}
