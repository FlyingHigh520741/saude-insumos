using System.ComponentModel.DataAnnotations;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Dtos;

// As respostas deste arquivo são "planas" (sem objetos dentro de objetos, fora a lista de itens)
// porque é assim que o app Android as consome: cada campo vai direto para a tela.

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

/// <summary>Item que passa a fazer parte do estoque de uma unidade.</summary>
public class NovoEstoqueRequest
{
    /// <example>1</example>
    [Required(ErrorMessage = "A unidade é obrigatória (unidadeId).")]
    public int? UnidadeId { get; init; }

    /// <example>7</example>
    [Required(ErrorMessage = "O item é obrigatório (itemId).")]
    public int? ItemId { get; init; }

    /// <example>30</example>
    [Required(ErrorMessage = "A quantidade é obrigatória.")]
    [Range(0, 1_000_000, ErrorMessage = "A quantidade deve estar entre 0 e 1.000.000.")]
    public int? Quantidade { get; init; }

    /// <summary>Até este valor a situação é BAIXO. Padrão: 0.</summary>
    /// <example>10</example>
    [Range(0, 1_000_000, ErrorMessage = "A quantidade mínima deve estar entre 0 e 1.000.000.")]
    public int? QuantidadeMinima { get; init; }
}

/// <summary>Um item no estoque de uma unidade.</summary>
/// <param name="Id">Id do registro de estoque (usado no PATCH e no DELETE /api/estoques/{id}).</param>
/// <param name="UnidadeId">Unidade dona deste estoque.</param>
/// <param name="ItemId">Id do item no catálogo.</param>
/// <param name="ItemNome">Nome do item.</param>
/// <param name="Categoria">MEDICAMENTO, CESTA_BASICA, ALIMENTO ou HIGIENE.</param>
/// <param name="UnidadeMedida">Caixa, frasco, unidade etc.</param>
/// <param name="Quantidade">Quantidade atual.</param>
/// <param name="QuantidadeMinima">Até este valor a situação é BAIXO.</param>
/// <param name="Situacao">DISPONIVEL, BAIXO (até a quantidade mínima) ou EM_FALTA (zero).</param>
/// <param name="Disponivel">Verdadeiro quando há pelo menos uma unidade do item (DISPONIVEL ou BAIXO).</param>
/// <param name="AtualizadoEm">Quando a quantidade foi atualizada pela última vez (UTC).</param>
public record EstoqueResponse(
    int Id,
    int UnidadeId,
    int ItemId,
    string ItemNome,
    CategoriaItem Categoria,
    string UnidadeMedida,
    int Quantidade,
    int QuantidadeMinima,
    SituacaoEstoque Situacao,
    bool Disponivel,
    DateTime AtualizadoEm)
{
    public static EstoqueResponse De(Estoque e) => new(
        e.Id, e.UnidadeId, e.ItemId, e.Item.Nome, e.Item.Categoria, e.Item.UnidadeMedida,
        e.Quantidade, e.QuantidadeMinima, e.Situacao(), e.Quantidade > 0, e.AtualizadoEm);
}

/// <summary>Uma unidade e os itens que ela tem disponíveis agora (tela inicial do app).</summary>
/// <param name="UnidadeId">Id da unidade.</param>
/// <param name="UnidadeNome">Nome da unidade.</param>
/// <param name="Tipo">POSTO_SAUDE ou ONG.</param>
/// <param name="Endereco">Rua e número.</param>
/// <param name="Bairro">Bairro.</param>
/// <param name="Cidade">Cidade.</param>
/// <param name="Uf">Estado, com 2 letras.</param>
/// <param name="Telefone">Telefone, se informado.</param>
/// <param name="HorarioFuncionamento">Quando abre, se informado.</param>
/// <param name="Itens">Só os itens com quantidade maior que zero.</param>
public record DisponibilidadeResponse(
    int UnidadeId,
    string UnidadeNome,
    TipoUnidade Tipo,
    string Endereco,
    string Bairro,
    string Cidade,
    string Uf,
    string? Telefone,
    string? HorarioFuncionamento,
    List<EstoqueResponse> Itens)
{
    public static DisponibilidadeResponse De(Unidade u, IEnumerable<Estoque> disponiveis) => new(
        u.Id, u.Nome, u.Tipo, u.Endereco, u.Bairro, u.Cidade, u.Uf, u.Telefone, u.HorarioFuncionamento,
        disponiveis.OrderBy(e => e.Item.Nome).Select(EstoqueResponse.De).ToList());
}

/// <summary>Uma unidade com o estoque completo, inclusive o que está em falta (tela de detalhe do app).</summary>
/// <param name="Id">Id da unidade.</param>
/// <param name="Nome">Nome da unidade.</param>
/// <param name="Tipo">POSTO_SAUDE ou ONG.</param>
/// <param name="Endereco">Rua e número.</param>
/// <param name="Bairro">Bairro.</param>
/// <param name="Cidade">Cidade.</param>
/// <param name="Uf">Estado, com 2 letras.</param>
/// <param name="Telefone">Telefone, se informado.</param>
/// <param name="HorarioFuncionamento">Quando abre, se informado.</param>
/// <param name="UltimaAtualizacao">Atualização mais recente do estoque (UTC). Sem itens, a data de cadastro da unidade.</param>
/// <param name="Itens">Todos os itens do estoque, em ordem alfabética.</param>
public record DetalheUnidadeResponse(
    int Id,
    string Nome,
    TipoUnidade Tipo,
    string Endereco,
    string Bairro,
    string Cidade,
    string Uf,
    string? Telefone,
    string? HorarioFuncionamento,
    DateTime UltimaAtualizacao,
    List<EstoqueResponse> Itens)
{
    public static DetalheUnidadeResponse De(Unidade u, List<Estoque> estoque) => new(
        u.Id, u.Nome, u.Tipo, u.Endereco, u.Bairro, u.Cidade, u.Uf, u.Telefone, u.HorarioFuncionamento,
        estoque.Count > 0 ? estoque.Max(e => e.AtualizadoEm) : u.CriadoEm,
        estoque.OrderBy(e => e.Item.Nome).Select(EstoqueResponse.De).ToList());
}
