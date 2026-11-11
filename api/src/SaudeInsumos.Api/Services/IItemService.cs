using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Services;

/// <summary>Regras de negócio de itens.</summary>
public interface IItemService
{
    Task<List<ItemResponse>> ListarAsync(CategoriaItem? categoria, string? busca, bool incluirInativos);
    Task<ItemResponse> ObterAsync(int id);
    Task<ItemResponse> CriarAsync(ItemRequest request);
    Task<ItemResponse> AtualizarAsync(int id, ItemRequest request);
    Task RemoverAsync(int id);
}
