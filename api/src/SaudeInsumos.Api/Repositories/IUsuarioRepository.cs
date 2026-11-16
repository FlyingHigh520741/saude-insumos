using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Repositories;

public interface IUsuarioRepository
{
    Task<List<Usuario>> ListarAsync(PerfilUsuario? perfil);
    Task<Usuario?> ObterPorEmailAsync(string email);
    Task<Usuario?> ObterPorIdAsync(int id);
    Task<bool> ExisteComEmailAsync(string email);
    Task AdicionarAsync(Usuario usuario);
    Task RemoverAsync(Usuario usuario);
}
