using System.ComponentModel.DataAnnotations;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Dtos;

/// <summary>Dados para criar ou atualizar um item.</summary>
// Textos sem espaços nas pontas antes da validação, como em UnidadeRequest.
public class ItemRequest
{
    /// <example>Amoxicilina 500 mg</example>
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 120 caracteres.")]
    public string Nome { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <summary>MEDICAMENTO, CESTA_BASICA, ALIMENTO ou HIGIENE.</summary>
    [Required(ErrorMessage = "A categoria é obrigatória (MEDICAMENTO, CESTA_BASICA, ALIMENTO ou HIGIENE).")]
    public CategoriaItem? Categoria { get; init; }

    /// <example>caixa</example>
    [Required(ErrorMessage = "A unidade de medida é obrigatória.")]
    [StringLength(20, MinimumLength = 1, ErrorMessage = "A unidade de medida deve ter até 20 caracteres.")]
    public string UnidadeMedida { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <example>Antibiótico, caixa com 21 cápsulas</example>
    [StringLength(300, ErrorMessage = "A descrição deve ter no máximo 300 caracteres.")]
    public string? Descricao { get; init => field = value?.Trim(); }

    /// <summary>Itens refrigerados ficam em risco quando o sensor de temperatura dispara alerta.</summary>
    public bool RequerRefrigeracao { get; init; }

    public bool Ativo { get; init; } = true;
}

/// <summary>Item devolvido pela API.</summary>
public record ItemResponse(
    int Id,
    string Nome,
    CategoriaItem Categoria,
    string UnidadeMedida,
    string? Descricao,
    bool RequerRefrigeracao,
    bool Ativo)
{
    public static ItemResponse De(Item i) => new(
        i.Id, i.Nome, i.Categoria, i.UnidadeMedida, i.Descricao, i.RequerRefrigeracao, i.Ativo);
}
