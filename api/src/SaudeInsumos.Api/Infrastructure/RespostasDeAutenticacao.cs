using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace SaudeInsumos.Api.Infrastructure;

/// <summary>
/// Respostas 401 e 403 no mesmo formato (ProblemDetails) e idioma do resto da API.
/// Sem isto, o ASP.NET devolve só "Unauthorized" e "Forbidden".
/// </summary>
public static class RespostasDeAutenticacao
{
    public static JwtBearerEvents Eventos() => new()
    {
        // 401: sem token, token inválido ou expirado
        OnChallenge = async ctx =>
        {
            ctx.HandleResponse();
            var detalhe = ctx.AuthenticateFailure is SecurityTokenExpiredException
                ? "O token expirou. Faça login novamente."
                : "Faça login e envie o token no cabeçalho Authorization: Bearer {token}.";
            await Escrever(ctx.HttpContext, StatusCodes.Status401Unauthorized, "Não autenticado", detalhe);
        },

        // 403: token válido, mas o perfil não tem permissão
        OnForbidden = ctx => Escrever(ctx.HttpContext, StatusCodes.Status403Forbidden, "Acesso negado",
            "Seu perfil não tem permissão para esta operação.")
    };

    private static async Task Escrever(HttpContext http, int status, string titulo, string detalhe)
    {
        http.Response.StatusCode = status;
        var problemDetails = http.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails { Status = status, Title = titulo, Detail = detalhe }
        });
    }
}
