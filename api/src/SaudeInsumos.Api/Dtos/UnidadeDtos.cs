using System.ComponentModel.DataAnnotations;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Dtos;

/// <summary>Dados para criar ou atualizar uma unidade.</summary>
// Os textos chegam sem espaços nas pontas (init => field = value?.Trim()), então as
// regras de tamanho valem para o texto real: "  ab  " conta como "ab".
public class UnidadeRequest
{
    /// <example>UBS Parque das Árvores</example>
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 120 caracteres.")]
    public string Nome { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <summary>POSTO_SAUDE ou ONG.</summary>
    [Required(ErrorMessage = "O tipo é obrigatório (POSTO_SAUDE ou ONG).")]
    public TipoUnidade? Tipo { get; init; }

    /// <example>Rua das Palmeiras, 300</example>
    [Required(ErrorMessage = "O endereço é obrigatório.")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "O endereço deve ter entre 5 e 200 caracteres.")]
    public string Endereco { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <example>Parque das Árvores</example>
    [Required(ErrorMessage = "O bairro é obrigatório.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "O bairro deve ter entre 2 e 80 caracteres.")]
    public string Bairro { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <example>São Paulo</example>
    [Required(ErrorMessage = "A cidade é obrigatória.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "A cidade deve ter entre 2 e 80 caracteres.")]
    public string Cidade { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <example>SP</example>
    [Required(ErrorMessage = "A UF é obrigatória.")]
    [RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "A UF deve ter 2 letras.")]
    public string Uf { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <example>(11) 3000-1003</example>
    [RegularExpression(@"^[0-9()+\-\s]{8,20}$", ErrorMessage = "Telefone inválido.")]
    public string? Telefone { get; init => field = value?.Trim(); }

    /// <example>Seg a sex, 7h às 19h</example>
    [StringLength(120, ErrorMessage = "O horário deve ter no máximo 120 caracteres.")]
    public string? HorarioFuncionamento { get; init => field = value?.Trim(); }

    /// <summary>Unidade inativa não aparece para o cidadão.</summary>
    public bool Ativo { get; init; } = true;
}

/// <summary>Unidade devolvida pela API.</summary>
public record UnidadeResponse(
    int Id,
    string Nome,
    TipoUnidade Tipo,
    string Endereco,
    string Bairro,
    string Cidade,
    string Uf,
    string? Telefone,
    string? HorarioFuncionamento,
    bool Ativo,
    DateTime CriadoEm)
{
    public static UnidadeResponse De(Unidade u) => new(
        u.Id, u.Nome, u.Tipo, u.Endereco, u.Bairro, u.Cidade, u.Uf,
        u.Telefone, u.HorarioFuncionamento, u.Ativo, u.CriadoEm);
}
