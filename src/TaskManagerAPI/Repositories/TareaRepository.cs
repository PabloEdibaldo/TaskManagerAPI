using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs.Tareas;
using TaskManagerAPI.Models;
using TaskManagerAPI.Repositories.Interfaces;

namespace TaskManagerAPI.Repositories;

/// <summary>
/// Implementación del repositorio de tareas.
/// El listado con filtros usa el procedimiento almacenado <c>sp_GetTareasByFiltros</c>
/// para máximo rendimiento en MySQL.
/// </summary>
public class TareaRepository : ITareaRepository
{
    private readonly AppDbContext _context;

    public TareaRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<Tarea?> ObtenerPorIdAsync(int id) =>
        await _context.Tareas
            .Include(t => t.Usuario)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);

    /// <inheritdoc />
    /// <remarks>
    /// Llama al procedimiento almacenado <c>sp_GetTareasByFiltros</c> en MySQL.
    /// Devuelve la lista paginada y el total de registros en una sola consulta.
    /// </remarks>
    public async Task<(IEnumerable<TareaResponseDto> Tareas, int Total)> ObtenerPorFiltrosSpAsync(TareaFiltrosDto filtros)
    {
        var resultados = new List<TareaResponseDto>();
        int total = 0;

        var connStr = _context.Database.GetConnectionString()
            ?? throw new InvalidOperationException("Cadena de conexión no configurada.");

        await using var conn = new MySqlConnector.MySqlConnection(connStr);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "CALL sp_GetTareasByFiltros(@p_UsuarioId, @p_Estado, @p_Pagina, @p_TamanoPag)";
        cmd.CommandType = System.Data.CommandType.Text;

        cmd.Parameters.AddWithValue("@p_UsuarioId",  filtros.UsuarioId.HasValue ? (object)filtros.UsuarioId.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@p_Estado",     string.IsNullOrWhiteSpace(filtros.Estado) ? DBNull.Value : (object)filtros.Estado);
        cmd.Parameters.AddWithValue("@p_Pagina",     filtros.Pagina);
        cmd.Parameters.AddWithValue("@p_TamanoPag",  filtros.TamanoPag);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (total == 0)
                total = reader.GetInt32("TotalRegistros");

            resultados.Add(new TareaResponseDto
            {
                Id                  = reader.GetInt32("Id"),
                Titulo              = reader.GetString("Titulo"),
                Descripcion         = reader.IsDBNull("Descripcion") ? null : reader.GetString("Descripcion"),
                FechaVencimiento    = reader.IsDBNull("FechaVencimiento") ? null : DateOnly.FromDateTime(reader.GetDateTime("FechaVencimiento")),
                Estado              = reader.GetString("Estado"),
                UsuarioId           = reader.GetInt32("UsuarioId"),
                UsuarioNombre       = reader.GetString("UsuarioNombre"),
                UsuarioEmail        = reader.GetString("UsuarioEmail"),
                FechaCreacion       = reader.GetDateTime("FechaCreacion"),
                FechaActualizacion  = reader.IsDBNull("FechaActualizacion") ? null : reader.GetDateTime("FechaActualizacion")
            });
        }

        return (resultados, total);
    }

    /// <inheritdoc />
    public async Task<Tarea> CrearAsync(Tarea tarea)
    {
        _context.Tareas.Add(tarea);
        await _context.SaveChangesAsync();
        return tarea;
    }

    /// <inheritdoc />
    public async Task<Tarea> ActualizarAsync(Tarea tarea)
    {
        tarea.FechaActualizacion = DateTime.UtcNow;
        _context.Tareas.Update(tarea);
        await _context.SaveChangesAsync();
        return tarea;
    }

    /// <inheritdoc />
    public async Task EliminarAsync(Tarea tarea)
    {
        _context.Tareas.Remove(tarea);
        await _context.SaveChangesAsync();
    }

    /// <inheritdoc />
    public async Task<bool> ExisteAsync(int id) =>
        await _context.Tareas.AnyAsync(t => t.Id == id);
}
