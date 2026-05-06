using TaskManagerAPI.DTOs.Auth;
using TaskManagerAPI.Helpers;
using TaskManagerAPI.Models;
using TaskManagerAPI.Repositories.Interfaces;
using TaskManagerAPI.Services.Interfaces;

namespace TaskManagerAPI.Services;

/// <summary>
/// Servicio de autenticación: registro de usuarios y generación de JWT.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUsuarioRepository _usuarioRepo;
    private readonly JwtHelper          _jwtHelper;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUsuarioRepository usuarioRepo,
        JwtHelper jwtHelper,
        ILogger<AuthService> logger)
    {
        _usuarioRepo = usuarioRepo;
        _jwtHelper   = jwtHelper;
        _logger      = logger;
    }

    /// <inheritdoc />
    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto dto)
    {
        var usuario = await _usuarioRepo.ObtenerPorEmailAsync(dto.Email)
            ?? throw new UnauthorizedAccessException("Credenciales inválidas.");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, usuario.Password))
            throw new UnauthorizedAccessException("Credenciales inválidas.");

        if (!usuario.Activo)
            throw new UnauthorizedAccessException("La cuenta está desactivada.");

        var (token, expiracion) = _jwtHelper.GenerarToken(usuario);

        _logger.LogInformation("Usuario {Email} inició sesión correctamente.", usuario.Email);

        return new LoginResponseDto
        {
            Token      = token,
            Email      = usuario.Email,
            Nombre     = usuario.Nombre,
            Rol        = usuario.Rol,
            Expiracion = expiracion
        };
    }

    /// <inheritdoc />
    public async Task<int> RegistrarAsync(RegisterRequestDto dto)
    {
        var existe = await _usuarioRepo.ExisteEmailAsync(dto.Email);
        if (existe)
            throw new InvalidOperationException($"El email '{dto.Email}' ya está registrado.");

        var usuario = new Usuario
        {
            Nombre   = dto.Nombre.Trim(),
            Email    = dto.Email.ToLower().Trim(),
            Password = BCrypt.Net.BCrypt.HashPassword(dto.Password, workFactor: 12),
            Rol      = "User"
        };

        var creado = await _usuarioRepo.CrearAsync(usuario);
        _logger.LogInformation("Nuevo usuario registrado: {Email} (Id={Id})", creado.Email, creado.Id);
        return creado.Id;
    }
}
