namespace TaskManagerAPI.DTOs.Usuarios;

/// <summary>Información de usuario devuelta al cliente (sin contraseña).</summary>
public class UsuarioResponseDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
}
