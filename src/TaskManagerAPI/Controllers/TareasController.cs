using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.DTOs.Tareas;
using TaskManagerAPI.Helpers;
using TaskManagerAPI.Services.Interfaces;

namespace TaskManagerAPI.Controllers;

/// <summary>
/// CRUD completo de Tareas con filtros paginados mediante procedimiento almacenado.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class TareasController : ControllerBase
{
    private readonly ITareaService _tareaService;

    public TareasController(ITareaService tareaService)
    {
        _tareaService = tareaService;
    }

    // -------------------------------------------------------
    // GET /api/tareas?estado=Pendiente&pagina=1&tamanoPag=10
    // -------------------------------------------------------

    /// <summary>
    /// Lista tareas con filtros opcionales y paginación.
    /// Los usuarios con rol "User" solo ven sus propias tareas.
    /// Los "Admin" pueden filtrar por cualquier usuario.
    /// </summary>
    /// <param name="filtros">Parámetros de filtrado y paginación.</param>
    /// <returns>Lista paginada de tareas.</returns>
    /// <response code="200">Lista de tareas.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedApiResponse<TareaResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar([FromQuery] TareaFiltrosDto filtros)
    {
        var (usuarioId, rol) = ObtenerContextoUsuario();
        var resultado = await _tareaService.ObtenerPorFiltrosAsync(filtros, usuarioId, rol);

        return Ok(PagedApiResponse<TareaResponseDto>.Ok(
            resultado.Items,
            resultado.Total,
            resultado.Pagina,
            resultado.TamanoPag));
    }

    // -------------------------------------------------------
    // GET /api/tareas/{id}
    // -------------------------------------------------------

    /// <summary>
    /// Obtiene una tarea por su ID.
    /// </summary>
    /// <param name="id">ID de la tarea.</param>
    /// <response code="200">Tarea encontrada.</response>
    /// <response code="404">Tarea no encontrada.</response>
    /// <response code="403">Sin permisos para ver esta tarea.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<TareaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        var (usuarioId, rol) = ObtenerContextoUsuario();
        var tarea = await _tareaService.ObtenerPorIdAsync(id, usuarioId, rol);
        return Ok(ApiResponse<TareaResponseDto>.Ok(tarea));
    }

    // -------------------------------------------------------
    // POST /api/tareas
    // -------------------------------------------------------

    /// <summary>
    /// Crea una nueva tarea.
    /// El campo "usuarioId" solo puede ser especificado por Admin.
    /// </summary>
    /// <param name="dto">Datos de la nueva tarea.</param>
    /// <response code="201">Tarea creada.</response>
    /// <response code="400">Datos inválidos.</response>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TareaResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear([FromBody] TareaCreateDto dto)
    {
        var (usuarioId, rol) = ObtenerContextoUsuario();
        var tarea = await _tareaService.CrearAsync(dto, usuarioId, rol);
        return CreatedAtAction(nameof(ObtenerPorId), new { id = tarea.Id },
            ApiResponse<TareaResponseDto>.Ok(tarea, "Tarea creada correctamente."));
    }

    // -------------------------------------------------------
    // PUT /api/tareas/{id}
    // -------------------------------------------------------

    /// <summary>
    /// Actualiza una tarea existente (parcialmente).
    /// </summary>
    /// <param name="id">ID de la tarea a actualizar.</param>
    /// <param name="dto">Campos a modificar.</param>
    /// <response code="200">Tarea actualizada.</response>
    /// <response code="404">Tarea no encontrada.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<TareaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(int id, [FromBody] TareaUpdateDto dto)
    {
        var (usuarioId, rol) = ObtenerContextoUsuario();
        var tarea = await _tareaService.ActualizarAsync(id, dto, usuarioId, rol);
        return Ok(ApiResponse<TareaResponseDto>.Ok(tarea, "Tarea actualizada correctamente."));
    }

    // -------------------------------------------------------
    // DELETE /api/tareas/{id}  — solo Admin
    // -------------------------------------------------------

    /// <summary>
    /// Elimina una tarea. Solo accesible para el rol Admin.
    /// </summary>
    /// <param name="id">ID de la tarea a eliminar.</param>
    /// <response code="204">Tarea eliminada.</response>
    /// <response code="404">Tarea no encontrada.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(int id)
    {
        await _tareaService.EliminarAsync(id);
        return NoContent();
    }

    // -------------------------------------------------------
    // Helper: extrae Id y Rol del JWT actual
    // -------------------------------------------------------
    private (int UsuarioId, string Rol) ObtenerContextoUsuario()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue("sub")
               ?? throw new UnauthorizedAccessException("Token inválido.");

        var rol = User.FindFirstValue(ClaimTypes.Role) ?? "User";
        return (int.Parse(sub), rol);
    }
}
