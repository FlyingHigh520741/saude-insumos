using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Exceptions;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Repositories;

namespace SaudeInsumos.Api.Services;

/// <summary>Quem está pedindo a alteração. O controller monta a partir do token.</summary>
/// <param name="EhAdmin">Admin altera o estoque de qualquer unidade.</param>
/// <param name="UnidadeId">Unidade do gestor. Nulo para admin e cidadão.</param>
public record Solicitante(bool EhAdmin, int? UnidadeId);

public interface IEstoqueService
{
    Task<List<DisponibilidadeResponse>> BuscarDisponibilidadeAsync(string item);
    Task<List<EstoqueResponse>> ListarPorUnidadeAsync(int unidadeId);
    Task<EstoqueResponse> AtualizarAsync(int id, AtualizarEstoqueRequest request, Solicitante solicitante);
    Task<EstoqueResponse> AdicionarAsync(int unidadeId, NovoEstoqueRequest request, Solicitante solicitante);
}

public class EstoqueService(
    IEstoqueRepository estoques,
    IUnidadeRepository unidades,
    IItemRepository itens) : IEstoqueService
{
    /// <summary>
    /// "Onde encontro este item?" Primeiro as unidades onde há o item (disponível, depois baixo),
    /// com mais quantidade antes; por último as unidades onde está em falta.
    /// </summary>
    public async Task<List<DisponibilidadeResponse>> BuscarDisponibilidadeAsync(string item)
    {
        var encontrados = await estoques.BuscarDisponibilidadeAsync(item);
        return encontrados
            .OrderBy(e => e.Situacao())          // DISPONIVEL, BAIXO, EM_FALTA (ordem do enum)
            .ThenByDescending(e => e.Quantidade)
            .ThenBy(e => e.Unidade.Nome)
            .Select(DisponibilidadeResponse.De)
            .ToList();
    }

    public async Task<List<EstoqueResponse>> ListarPorUnidadeAsync(int unidadeId)
    {
        if (await unidades.ObterPorIdAsync(unidadeId) is null)
            throw new NaoEncontradoException($"Unidade {unidadeId} não encontrada.");

        var lista = await estoques.ListarPorUnidadeAsync(unidadeId);
        return lista.Select(EstoqueResponse.De).ToList();
    }

    public async Task<EstoqueResponse> AtualizarAsync(int id, AtualizarEstoqueRequest request, Solicitante solicitante)
    {
        var estoque = await estoques.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Estoque {id} não encontrado.");

        GarantirQuePodeAlterar(estoque.UnidadeId, solicitante);

        estoque.Quantidade = request.Quantidade!.Value;
        if (request.QuantidadeMinima is int minima)
            estoque.QuantidadeMinima = minima;
        // A data mostrada ao cidadão ("atualizado às 14h") vem daqui
        estoque.AtualizadoEm = DateTime.UtcNow;

        await estoques.SalvarAlteracoesAsync();
        return EstoqueResponse.De(estoque);
    }

    public async Task<EstoqueResponse> AdicionarAsync(int unidadeId, NovoEstoqueRequest request, Solicitante solicitante)
    {
        if (await unidades.ObterPorIdAsync(unidadeId) is null)
            throw new NaoEncontradoException($"Unidade {unidadeId} não encontrada.");

        GarantirQuePodeAlterar(unidadeId, solicitante);

        var item = await itens.ObterPorIdAsync(request.ItemId!.Value)
            ?? throw new DadosInvalidosException($"O item {request.ItemId} não existe.");

        if (await estoques.ExisteAsync(unidadeId, item.Id))
            throw new ConflitoException(
                $"A unidade já tem '{item.Nome}' no estoque. Para mudar a quantidade, use PUT /api/estoques/{{id}}.");

        var estoque = new Estoque
        {
            UnidadeId = unidadeId,
            ItemId = item.Id,
            Item = item,
            Quantidade = request.Quantidade!.Value,
            QuantidadeMinima = request.QuantidadeMinima ?? 0
        };

        await estoques.AdicionarAsync(estoque);
        return EstoqueResponse.De(estoque);
    }

    /// <summary>Admin altera qualquer unidade; gestor, só a própria.</summary>
    private static void GarantirQuePodeAlterar(int unidadeId, Solicitante solicitante)
    {
        if (!solicitante.EhAdmin && solicitante.UnidadeId != unidadeId)
            throw new AcessoNegadoException("Você só pode alterar o estoque da sua unidade.");
    }
}
