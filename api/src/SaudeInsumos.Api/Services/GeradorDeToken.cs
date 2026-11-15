using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SaudeInsumos.Api.Data;
using SaudeInsumos.Api.Infrastructure;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Services;

/// <summary>Token pronto para devolver ao app, com a data em que expira.</summary>
public record TokenGerado(string Token, DateTime ExpiraEm);

public interface IGeradorDeToken
{
    TokenGerado Gerar(Usuario usuario);
}

/// <summary>
/// Monta o JWT assinado com HMAC-SHA256. O token leva só o necessário para autorizar:
/// id, nome, e-mail, perfil e, para o gestor, a unidade. Nunca leva senha nem hash.
/// </summary>
public class GeradorDeToken(ConfiguracaoJwt config) : IGeradorDeToken
{
    public TokenGerado Gerar(Usuario usuario)
    {
        var expiraEm = DateTime.UtcNow.AddMinutes(config.ValidadeMinutos);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Name, usuario.Nome),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            // "CIDADAO", "GESTOR" ou "ADMIN": é este valor que o [Authorize(Roles = ...)] confere
            new(ClaimsDoToken.Perfil, SnakeCaseEnumConverter<PerfilUsuario>.ParaTexto(usuario.Perfil))
        };
        if (usuario.UnidadeId is int unidadeId)
            claims.Add(new(ClaimsDoToken.Unidade, unidadeId.ToString()));

        var descritor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expiraEm,
            Issuer = config.Emissor,
            Audience = config.Publico,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config.Chave)),
                SecurityAlgorithms.HmacSha256)
        };

        return new TokenGerado(new JsonWebTokenHandler().CreateToken(descritor), expiraEm);
    }
}

/// <summary>Nomes das informações que vão dentro do token.</summary>
public static class ClaimsDoToken
{
    public const string Perfil = "role";
    public const string Unidade = "unidade_id";
}
