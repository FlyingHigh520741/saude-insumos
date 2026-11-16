using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Api.Infrastructure;

/// <summary>
/// Perfis de acesso, com os mesmos valores do banco e do token.
/// Uso nos controllers: [Authorize(Roles = Perfis.Admin)].
/// A tabela de permissões por endpoint está em docs/seguranca/permissoes.md.
/// </summary>
public static class Perfis
{
    public const string Cidadao = "CIDADAO";
    public const string Gestor = "GESTOR";
    public const string Admin = "ADMIN";

    /// <summary>Para [Authorize(Roles = Perfis.GestorOuAdmin)]: aceita qualquer um dos dois.</summary>
    public const string GestorOuAdmin = Gestor + "," + Admin;
}

/// <summary>Atalhos para ler, nos controllers, quem é o usuário dono do token.</summary>
public static class UsuarioLogado
{
    public static int Id(this ClaimsPrincipal usuario) =>
        int.Parse(usuario.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);

    /// <summary>Unidade do gestor. Nulo para cidadão e admin.</summary>
    public static int? UnidadeId(this ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirst(ClaimsDoToken.Unidade)?.Value, out var id) ? id : null;

    public static bool EhAdmin(this ClaimsPrincipal usuario) => usuario.IsInRole(Perfis.Admin);
}
