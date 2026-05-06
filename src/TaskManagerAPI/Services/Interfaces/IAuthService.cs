using TaskManagerAPI.DTOs.Auth;

namespace TaskManagerAPI.Services.Interfaces;

/// <summary>Contrato para el servicio de autenticación.</summary>
public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto dto);
    Task<int> RegistrarAsync(RegisterRequestDto dto);
}
