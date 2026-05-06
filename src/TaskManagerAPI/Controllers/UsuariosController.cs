using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.DTOs.Usuarios;
using TaskManagerAPI.Helpers;
using TaskManagerAPI.Services.Interfaces;

namespace TaskManagerAPI.Controllers;

/// <summary>
/// Gestión de perfiles de usuario y administración de cuentas.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class UsuariosController : ControllerBase
{
    private readonly IUsuarioService _usuarioService;

    public UsuariosController(IUsuarioService usuarioService)
    {
        _usuarioService = usuarioService;
    }

    /// <summary>
    /// Obtiene el perfil del usuario autenticado.
    /// </summary>
    /// <response code="200">Perfil del usuario.</response>
    [HttpGet("me")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPerfil()
    {
        var id = ObtenerIdUsuario();
        var usuario = await _usuarioService.ObtenerPorIdAsync(id);
        return Ok(ApiResponse<UsuarioResponseDto>.Ok(usuario));
    }

    /// <summary>
    /// Actualiza el perfil del usuario autenticado (nombre y/o contraseña).
    /// </summary>
    /// <param name="dto">Datos a actualizar.</param>
    /// <response code="200">Perfil actualizado.</response>
    /// <response code="400">Datos inválidos.</response>
    [HttpPut("me")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ActualizarPerfil([FromBody] UsuarioUpdateDto dto)
    {
        var (id, rol) = ObtenerContextoUsuario();
        var usuario = await _usuarioService.ActualizarAsync(id, dto, id, rol);
        return Ok(ApiResponse<UsuarioResponseDto>.Ok(usuario, "Perfil actualizado correctamente."));
    }

    /// <summary>
    /// [Admin] Lista todos los usuarios del sistema.
    /// </summary>
    /// <response code="200">Lista de usuarios.</response>
    /// <response code="403">Acceso solo para Admin.</response>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<UsuarioResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarTodos()
    {
        var usuarios = await _usuarioService.ObtenerTodosAsync();
        return Ok(ApiResponse<IEnumerable<UsuarioResponseDto>>.Ok(usuarios));
    }

    /// <summary>
    /// [Admin] Obtiene un usuario por su ID.
    /// </summary>
    /// <param name="id">ID del usuario.</param>
    /// <response code="200">Usuario encontrado.</response>
    /// <response code="404">Usuario no encontrado.</response>
    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        var usuario = await _usuarioService.ObtenerPorIdAsync(id);
        return Ok(ApiResponse<UsuarioResponseDto>.Ok(usuario));
    }

    /// <summary>
    /// [Admin] Actualiza el perfil de cualquier usuario por ID.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarUsuario(int id, [FromBody] UsuarioUpdateDto dto)
    {
        var usuario = await _usuarioService.ActualizarAsync(id, dto, id, "Admin");
        return Ok(ApiResponse<UsuarioResponseDto>.Ok(usuario, "Usuario actualizado correctamente."));
    }

    // -------------------------------------------------------
    // Helpers
    // -------------------------------------------------------
    private int ObtenerIdUsuario()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue("sub")
               ?? throw new UnauthorizedAccessException("Token inválido.");
        return int.Parse(sub);
    }

    private (int Id, string Rol) ObtenerContextoUsuario()
    {
        var id  = ObtenerIdUsuario();
        var rol = User.FindFirstValue(ClaimTypes.Role) ?? "User";
        return (id, rol);
    }
}
