using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace SaudeInsumos.Api.Infrastructure;

/// <summary>
/// Limite de tentativas de login e cadastro por endereço IP, contra ataques de força bruta
/// (alguém testando milhares de senhas). Passou do limite: 429 Too Many Requests.
/// Uso no controller: [EnableRateLimiting(LimiteDeTentativas.Login)].
/// </summary>
public static class LimiteDeTentativas
{
    public const string Login = "login";

    // 5 tentativas por minuto por IP: suficiente para quem errou a senha, inviável para quem testa senhas em massa
    private const int TentativasPorJanela = 5;
    private static readonly TimeSpan Janela = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddLimiteDeTentativas(this IServiceCollection services) =>
        services.AddRateLimiter(o =>
        {
            o.AddPolicy(Login, http => RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: http.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = TentativasPorJanela,
                    Window = Janela,
                    QueueLimit = 0
                }));

            o.OnRejected = async (ctx, ct) =>
            {
                var http = ctx.HttpContext;
                http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                http.Response.Headers.RetryAfter = ((int)Janela.TotalSeconds).ToString();

                var problemDetails = http.RequestServices.GetRequiredService<IProblemDetailsService>();
                await problemDetails.WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = http,
                    ProblemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Muitas tentativas",
                        Detail = $"Limite de {TentativasPorJanela} tentativas por minuto atingido. Aguarde 1 minuto e tente de novo."
                    }
                });
            };
        });
}
