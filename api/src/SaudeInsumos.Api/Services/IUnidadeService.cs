using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Services;

/// <summary>Regras de negócio de unidades.</summary>
public interface IUnidadeService
{
    Task<List<UnidadeResponse>> ListarAsync(TipoUnidade? tipo, string? cidade, bool incluirInativas);
    Task<UnidadeResponse> ObterAsync(int id);
    Task<UnidadeResponse> CriarAsync(UnidadeRequest request);
    Task<UnidadeResponse> AtualizarAsync(int id, UnidadeRequest request);
    Task RemoverAsync(int id);
}
