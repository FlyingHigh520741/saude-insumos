using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SaudeInsumos.Api.Exceptions;

namespace SaudeInsumos.Api.Infrastructure;

/// <summary>
/// Converte exceções em respostas HTTP padronizadas (ProblemDetails, RFC 9457).
/// Erros inesperados viram 500 com mensagem genérica: detalhes internos (stack trace,
/// SQL, nomes de tabelas) ficam só no log do servidor e nunca vão para o cliente.
/// </summary>
public sealed class TratadorDeExcecoes(
    IProblemDetailsService problemDetails,
    ILogger<TratadorDeExcecoes> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, titulo, detalhe) = exception switch
        {
            NaoEncontradoException e => (StatusCodes.Status404NotFound, "Recurso não encontrado", e.Message),
            ConflitoException e => (StatusCodes.Status409Conflict, "Conflito", e.Message),
            DadosInvalidosException e => (StatusCodes.Status400BadRequest, "Dados inválidos", e.Message),
            NaoAutorizadoException e => (StatusCodes.Status401Unauthorized, "Não autenticado", e.Message),
            AcessoNegadoException e => (StatusCodes.Status403Forbidden, "Acesso negado", e.Message),

            // Rede de segurança: se duas requisições passarem juntas pela validação do Service,
            // a constraint do banco ainda barra, e o cliente recebe 409 em vez de 500.
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                (StatusCodes.Status409Conflict, "Conflito", "Já existe um registro com esses dados."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } =>
                (StatusCodes.Status409Conflict, "Conflito", "O registro está vinculado a outros dados."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.CheckViolation } } =>
                (StatusCodes.Status400BadRequest, "Dados inválidos", "Os dados violam uma regra de negócio."),

            _ => (StatusCodes.Status500InternalServerError, "Erro interno",
                  "Ocorreu um erro inesperado. Tente novamente mais tarde.")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Erro não tratado em {Metodo} {Caminho}",
                context.Request.Method, context.Request.Path);
        else
            logger.LogInformation("{Status} em {Metodo} {Caminho}: {Mensagem}",
                status, context.Request.Method, context.Request.Path, detalhe);

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails { Status = status, Title = titulo, Detail = detalhe }
        });
    }
}
