using System.ComponentModel.DataAnnotations;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Dtos;

/// <summary>Dados para o cidadão criar a própria conta.</summary>
// A senha não passa pelo Trim: espaços fazem parte dela.
public class RegistroRequest
{
    /// <example>Ana Souza</example>
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 120 caracteres.")]
    public string Nome { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <example>ana.souza@email.com</example>
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [StringLength(160, ErrorMessage = "O e-mail deve ter no máximo 160 caracteres.")]
    public string Email { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <summary>De 8 a 64 caracteres, com pelo menos uma letra e um número.</summary>
    /// <example>Senha@123</example>
    [Required(ErrorMessage = "A senha é obrigatória.")]
    [StringLength(64, MinimumLength = 8, ErrorMessage = "A senha deve ter entre 8 e 64 caracteres.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "A senha deve ter pelo menos uma letra e um número.")]
    public string Senha { get; init; } = string.Empty;
}

/// <summary>Dados para o admin cadastrar um usuário de qualquer perfil.</summary>
// Herda nome, e-mail e senha (com as mesmas validações) do cadastro do cidadão.
public class NovoUsuarioRequest : RegistroRequest
{
    /// <summary>CIDADAO, GESTOR ou ADMIN.</summary>
    /// <example>GESTOR</example>
    [Required(ErrorMessage = "O perfil é obrigatório (CIDADAO, GESTOR ou ADMIN).")]
    public PerfilUsuario? Perfil { get; init; }

    /// <summary>Obrigatório para GESTOR (a unidade que ele administra). Deve ficar vazio nos outros perfis.</summary>
    /// <example>2</example>
    public int? UnidadeId { get; init; }
}

/// <summary>E-mail e senha para entrar no sistema.</summary>
public class LoginRequest
{
    /// <example>maria@email.com</example>
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    public string Email { get; init => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <example>Senha@123</example>
    [Required(ErrorMessage = "A senha é obrigatória.")]
    public string Senha { get; init; } = string.Empty;
}

/// <summary>Token de acesso e dados do usuário logado.</summary>
/// <param name="Token">Enviar nas próximas requisições no cabeçalho Authorization: Bearer {token}.</param>
/// <param name="ExpiraEm">Data e hora (UTC) em que o token deixa de valer.</param>
/// <param name="Usuario">Quem fez login.</param>
public record LoginResponse(string Token, DateTime ExpiraEm, UsuarioResponse Usuario);

/// <summary>Usuário devolvido pela API. Senha e hash nunca saem daqui.</summary>
public record UsuarioResponse(int Id, string Nome, string Email, PerfilUsuario Perfil, int? UnidadeId)
{
    public static UsuarioResponse De(Usuario u) => new(u.Id, u.Nome, u.Email, u.Perfil, u.UnidadeId);
}
