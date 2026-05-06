namespace TaskManagerAPI.Helpers;

/// <summary>
/// Wrapper estándar para todas las respuestas de la API.
/// Garantiza un formato JSON consistente en todos los endpoints.
/// </summary>
/// <typeparam name="T">Tipo del dato devuelto.</typeparam>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public IEnumerable<string>? Errors { get; set; }

    public static ApiResponse<T> Ok(T data, string message = "Operación exitosa") =>
        new() { Success = true, Message = message, Data = data };

    public static ApiResponse<T> Fail(string message, IEnumerable<string>? errors = null) =>
        new() { Success = false, Message = message, Errors = errors };
}

/// <summary>Respuesta paginada estándar.</summary>
public class PagedApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public IEnumerable<T> Data { get; set; } = Enumerable.Empty<T>();
    public int TotalRegistros { get; set; }
    public int Pagina { get; set; }
    public int TamanoPag { get; set; }
    public int TotalPaginas => (int)Math.Ceiling((double)TotalRegistros / TamanoPag);

    public static PagedApiResponse<T> Ok(IEnumerable<T> data, int total, int pagina, int tamanoPag) =>
        new()
        {
            Success = true,
            Message = "Operación exitosa",
            Data = data,
            TotalRegistros = total,
            Pagina = pagina,
            TamanoPag = tamanoPag
        };
}
