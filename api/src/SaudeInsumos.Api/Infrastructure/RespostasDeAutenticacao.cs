using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using SaudeInsumos.Api.Exceptions;
using SaudeInsumos.Api.Repositories;

namespace SaudeInsumos.Api.Infrastructure;

/// <summary>
/// Conferência da conta a cada requisição e respostas 401 e 403 no mesmo formato
/// (ProblemDetails) e idioma do resto da API. Sem isto, o ASP.NET devolve só
/// "Unauthorized" e "Forbidden", e um token continuaria valendo depois de a conta ser removida.
/// </summary>
public static class RespostasDeAutenticacao
{
    public static JwtBearerEvents Eventos() => new()
    {
        // O token vale por 2 horas, mas a conta pode ser removida ou desativada antes disso.
        // Por isso, a cada requisição com token, confere no banco se a conta ainda existe e está ativa.
        OnTokenValidated = async ctx =>
        {
            var usuarios = ctx.HttpContext.RequestServices.GetRequiredService<IUsuarioRepository>();
            var usuario = await usuarios.ObterPorIdAsync(ctx.Principal!.Id());
            if (usuario is null || !usuario.Ativo)
                ctx.Fail(new NaoAutorizadoException("Esta conta foi removida ou desativada."));
        },

        // 401: sem token, token inválido ou expirado, ou conta que não vale mais
        OnChallenge = async ctx =>
        {
            ctx.HandleResponse();
            var detalhe = ctx.AuthenticateFailure switch
            {
                SecurityTokenExpiredException => "O token expirou. Faça login novamente.",
                NaoAutorizadoException contaInvalida => contaInvalida.Message,
                _ => "Faça login e envie o token no cabeçalho Authorization: Bearer {token}."
            };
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
