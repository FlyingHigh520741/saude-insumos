using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Repositories;

/// <summary>Acesso a dados de itens. Só conversa com o banco; regras ficam no Service.</summary>
public interface IItemRepository
{
    Task<List<Item>> ListarAsync(CategoriaItem? categoria, string? busca, bool incluirInativos);
    Task<Item?> ObterPorIdAsync(int id);
    Task<bool> ExisteComNomeAsync(string nome, int? ignorarId = null);
    Task<bool> PossuiEstoqueAsync(int id);
    Task AdicionarAsync(Item item);
    Task SalvarAlteracoesAsync();
    Task RemoverAsync(Item item);
}
