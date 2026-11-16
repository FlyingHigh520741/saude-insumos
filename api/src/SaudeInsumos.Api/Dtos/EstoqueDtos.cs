using System.ComponentModel.DataAnnotations;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Dtos;

/// <summary>Nova quantidade de um item no estoque da unidade.</summary>
public class AtualizarEstoqueRequest
{
    /// <example>42</example>
    [Required(ErrorMessage = "A quantidade é obrigatória.")]
    [Range(0, 1_000_000, ErrorMessage = "A quantidade deve estar entre 0 e 1.000.000.")]
    public int? Quantidade { get; init; }

    /// <summary>Opcional. Se não for enviada, o mínimo atual é mantido.</summary>
    /// <example>20</example>
    [Range(0, 1_000_000, ErrorMessage = "A quantidade mínima deve estar entre 0 e 1.000.000.")]
    public int? QuantidadeMinima { get; init; }
}

/// <summary>Item que passa a fazer parte do estoque da unidade.</summary>
public class NovoEstoqueRequest
{
    /// <example>7</example>
    [Required(ErrorMessage = "O item é obrigatório (itemId).")]
    public int? ItemId { get; init; }

    /// <example>30</example>
    [Required(ErrorMessage = "A quantidade é obrigatória.")]
    [Range(0, 1_000_000, ErrorMessage = "A quantidade deve estar entre 0 e 1.000.000.")]
    public int? Quantidade { get; init; }

    /// <summary>Abaixo deste valor a situação vira BAIXO. Padrão: 0.</summary>
    /// <example>10</example>
    [Range(0, 1_000_000, ErrorMessage = "A quantidade mínima deve estar entre 0 e 1.000.000.")]
    public int? QuantidadeMinima { get; init; }
}

/// <summary>Um item no estoque de uma unidade.</summary>
/// <param name="Id">Id do registro de estoque (usado no PUT /api/estoques/{id}).</param>
/// <param name="UnidadeId">Unidade dona deste estoque.</param>
/// <param name="Item">O item estocado.</param>
/// <param name="Quantidade">Quantidade atual.</param>
/// <param name="QuantidadeMinima">Até este valor a situação é BAIXO.</param>
/// <param name="Situacao">DISPONIVEL, BAIXO (até a quantidade mínima) ou EM_FALTA (zero).</param>
/// <param name="AtualizadoEm">Quando a quantidade foi atualizada pela última vez (UTC).</param>
public record EstoqueResponse(
    int Id,
    int UnidadeId,
    ItemResumo Item,
    int Quantidade,
    int QuantidadeMinima,
    SituacaoEstoque Situacao,
    DateTime AtualizadoEm)
{
    public static EstoqueResponse De(Estoque e) => new(
        e.Id, e.UnidadeId, ItemResumo.De(e.Item), e.Quantidade, e.QuantidadeMinima, e.Situacao(), e.AtualizadoEm);
}

/// <summary>Onde encontrar um item: a unidade, a quantidade e a situação.</summary>
/// <param name="Unidade">Onde fica e quando abre.</param>
/// <param name="Item">O item encontrado.</param>
/// <param name="Quantidade">Quantidade atual na unidade.</param>
/// <param name="Situacao">DISPONIVEL, BAIXO ou EM_FALTA.</param>
/// <param name="AtualizadoEm">Quando o gestor atualizou essa quantidade pela última vez (UTC).</param>
public record DisponibilidadeResponse(
    UnidadeResumo Unidade,
    ItemResumo Item,
    int Quantidade,
    SituacaoEstoque Situacao,
    DateTime AtualizadoEm)
{
    public static DisponibilidadeResponse De(Estoque e) => new(
        UnidadeResumo.De(e.Unidade), ItemResumo.De(e.Item), e.Quantidade, e.Situacao(), e.AtualizadoEm);
}

/// <summary>O que o cidadão precisa saber da unidade para ir até lá.</summary>
public record UnidadeResumo(
    int Id, string Nome, TipoUnidade Tipo, string Endereco, string Bairro, string Cidade,
    string? Telefone, string? HorarioFuncionamento)
{
    public static UnidadeResumo De(Unidade u) => new(
        u.Id, u.Nome, u.Tipo, u.Endereco, u.Bairro, u.Cidade, u.Telefone, u.HorarioFuncionamento);
}

public record ItemResumo(int Id, string Nome, CategoriaItem Categoria, string UnidadeMedida)
{
    public static ItemResumo De(Item i) => new(i.Id, i.Nome, i.Categoria, i.UnidadeMedida);
}
