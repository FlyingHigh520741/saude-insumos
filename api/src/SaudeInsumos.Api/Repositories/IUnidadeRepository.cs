using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Repositories;

/// <summary>Acesso a dados de unidades. Só conversa com o banco; regras ficam no Service.</summary>
public interface IUnidadeRepository
{
    Task<List<Unidade>> ListarAsync(TipoUnidade? tipo, string? cidade, bool incluirInativas);
    Task<Unidade?> ObterPorIdAsync(int id);
    Task<bool> ExisteComNomeAsync(string nome, string cidade, int? ignorarId = null);
    Task<bool> PossuiVinculosAsync(int id);
    Task AdicionarAsync(Unidade unidade);
    Task SalvarAlteracoesAsync();
    Task RemoverAsync(Unidade unidade);
}
