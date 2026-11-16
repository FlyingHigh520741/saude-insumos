using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Exceptions;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Repositories;

namespace SaudeInsumos.Api.Services;

public interface IEstoqueService
{
    Task<List<DisponibilidadeResponse>> BuscarDisponibilidadeAsync(string? busca);
    Task<DetalheUnidadeResponse> DetalharUnidadeAsync(int unidadeId);
    Task<EstoqueResponse> AtualizarAsync(int id, AtualizarEstoqueRequest request, Solicitante solicitante);
    Task<EstoqueResponse> AdicionarAsync(NovoEstoqueRequest request, Solicitante solicitante);
    Task RemoverAsync(int id, Solicitante solicitante);
}

public class EstoqueService(
    IEstoqueRepository estoques,
    IUnidadeRepository unidades,
    IItemRepository itens) : IEstoqueService
{
    private const string SoSuaUnidade = "Você só pode alterar o estoque da sua unidade.";

    /// <summary>
    /// Tela inicial do app. Sem busca: todas as unidades ativas, cada uma com o que tem disponível
    /// (uma unidade sem nada disponível aparece com a lista vazia). Com busca ("insulina"): só as
    /// unidades que têm o item agora, com mais quantidade primeiro. Quem está em falta não aparece,
    /// e é isso que evita a viagem perdida.
    /// </summary>
    public async Task<List<DisponibilidadeResponse>> BuscarDisponibilidadeAsync(string? busca)
    {
        var termo = string.IsNullOrWhiteSpace(busca) ? null : busca;
        var disponiveis = await estoques.ListarDisponiveisAsync(termo);

        if (termo is null)
        {
            var porUnidade = disponiveis.ToLookup(e => e.UnidadeId);
            var ativas = await unidades.ListarAsync(tipo: null, cidade: null, incluirInativas: false);
            return ativas.Select(u => DisponibilidadeResponse.De(u, porUnidade[u.Id])).ToList();
        }

        return disponiveis
            .GroupBy(e => e.UnidadeId)
            .OrderByDescending(grupo => grupo.Sum(e => e.Quantidade))
            .ThenBy(grupo => grupo.First().Unidade.Nome)
            .Select(grupo => DisponibilidadeResponse.De(grupo.First().Unidade, grupo))
            .ToList();
    }

    /// <summary>Tela de detalhe: a unidade com o estoque completo, inclusive o que está em falta.</summary>
    public async Task<DetalheUnidadeResponse> DetalharUnidadeAsync(int unidadeId)
    {
        var unidade = await unidades.ObterPorIdAsync(unidadeId)
            ?? throw new NaoEncontradoException($"Unidade {unidadeId} não encontrada.");

        return DetalheUnidadeResponse.De(unidade, await estoques.ListarPorUnidadeAsync(unidadeId));
    }

    public async Task<EstoqueResponse> AtualizarAsync(int id, AtualizarEstoqueRequest request, Solicitante solicitante)
    {
        var estoque = await ObterOuFalharAsync(id);
        solicitante.GarantirAcessoA(estoque.UnidadeId, SoSuaUnidade);

        estoque.Quantidade = request.Quantidade!.Value;
        if (request.QuantidadeMinima is int minima)
            estoque.QuantidadeMinima = minima;
        // A data mostrada ao cidadão ("atualizado há 10 min") vem daqui
        estoque.AtualizadoEm = DateTime.UtcNow;

        await estoques.SalvarAlteracoesAsync();
        return EstoqueResponse.De(estoque);
    }

    public async Task<EstoqueResponse> AdicionarAsync(NovoEstoqueRequest request, Solicitante solicitante)
    {
        var unidadeId = request.UnidadeId!.Value;

        // A permissão vem antes de qualquer consulta: o gestor de outra unidade recebe 403
        // sem descobrir se a unidade ou o item existem.
        solicitante.GarantirAcessoA(unidadeId, SoSuaUnidade);

        if (await unidades.ObterPorIdAsync(unidadeId) is null)
            throw new DadosInvalidosException($"A unidade {unidadeId} não existe.");

        var item = await itens.ObterPorIdAsync(request.ItemId!.Value)
            ?? throw new DadosInvalidosException($"O item {request.ItemId} não existe.");

        if (await estoques.ExisteAsync(unidadeId, item.Id))
            throw new ConflitoException(
                $"A unidade já tem '{item.Nome}' no estoque. Para mudar a quantidade, use PATCH /api/estoques/{{id}}.");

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

    /// <summary>Tira o item do estoque da unidade (ela deixa de oferecê-lo). O item continua no catálogo.</summary>
    public async Task RemoverAsync(int id, Solicitante solicitante)
    {
        var estoque = await ObterOuFalharAsync(id);
        solicitante.GarantirAcessoA(estoque.UnidadeId, SoSuaUnidade);
        await estoques.RemoverAsync(estoque);
    }

    private async Task<Estoque> ObterOuFalharAsync(int id) =>
        await estoques.ObterPorIdAsync(id)
        ?? throw new NaoEncontradoException($"Estoque {id} não encontrado.");
}
