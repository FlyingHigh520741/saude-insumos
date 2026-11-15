using SaudeInsumos.Api.Dtos;

namespace SaudeInsumos.Api.Services;

public interface IAuthService
{
    Task<UsuarioResponse> RegistrarAsync(RegistroRequest request);
    Task<LoginResponse> EntrarAsync(LoginRequest request);
    Task<UsuarioResponse> ObterUsuarioLogadoAsync(int id);
}
