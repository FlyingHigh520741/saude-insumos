using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Exceptions;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Repositories;

namespace SaudeInsumos.Api.Services;

public class ItemService(IItemRepository repositorio) : IItemService
{
    public async Task<List<ItemResponse>> ListarAsync(CategoriaItem? categoria, string? busca, bool incluirInativos)
    {
        var itens = await repositorio.ListarAsync(categoria, busca, incluirInativos);
        return itens.Select(ItemResponse.De).ToList();
    }

    public async Task<ItemResponse> ObterAsync(int id) =>
        ItemResponse.De(await ObterOuFalharAsync(id));

    public async Task<ItemResponse> CriarAsync(ItemRequest request)
    {
        var item = new Item();
        Aplicar(item, request);

        if (await repositorio.ExisteComNomeAsync(item.Nome))
            throw new ConflitoException($"Já existe um item chamado '{item.Nome}'.");

        await repositorio.AdicionarAsync(item);
        return ItemResponse.De(item);
    }

    public async Task<ItemResponse> AtualizarAsync(int id, ItemRequest request)
    {
        var item = await ObterOuFalharAsync(id);
        Aplicar(item, request);

        if (await repositorio.ExisteComNomeAsync(item.Nome, ignorarId: id))
            throw new ConflitoException($"Já existe um item chamado '{item.Nome}'.");

        await repositorio.SalvarAlteracoesAsync();
        return ItemResponse.De(item);
    }

    public async Task RemoverAsync(int id)
    {
        var item = await ObterOuFalharAsync(id);

        if (await repositorio.PossuiEstoqueAsync(id))
            throw new ConflitoException(
                "O item está no estoque de alguma unidade e não pode ser excluído. " +
                "Desative-o com PUT enviando \"ativo\": false.");

        await repositorio.RemoverAsync(item);
    }

    private async Task<Item> ObterOuFalharAsync(int id) =>
        await repositorio.ObterPorIdAsync(id)
        ?? throw new NaoEncontradoException($"Item {id} não encontrado.");

    private static void Aplicar(Item item, ItemRequest request)
    {
        item.Nome = request.Nome.Trim();
        item.Categoria = request.Categoria!.Value;
        item.UnidadeMedida = request.UnidadeMedida.Trim().ToLowerInvariant();
        item.Descricao = string.IsNullOrWhiteSpace(request.Descricao) ? null : request.Descricao.Trim();
        item.RequerRefrigeracao = request.RequerRefrigeracao;
        item.Ativo = request.Ativo;
    }
}
