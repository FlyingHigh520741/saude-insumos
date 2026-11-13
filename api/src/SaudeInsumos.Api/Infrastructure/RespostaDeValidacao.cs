using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace SaudeInsumos.Api.Infrastructure;

/// <summary>
/// Monta a resposta 400 de validação no formato ProblemDetails, em português.
/// Erros de leitura do JSON (campo com tipo errado, enum desconhecido, JSON malformado)
/// chegam com chaves como "$.tipo"; aqui eles viram o nome do campo e uma mensagem genérica.
/// </summary>
public static class RespostaDeValidacao
{
    public static IActionResult Criar(ActionContext ctx)
    {
        var factory = ctx.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problema = factory.CreateValidationProblemDetails(
            ctx.HttpContext, ctx.ModelState, StatusCodes.Status400BadRequest, "Dados inválidos");

        var erros = new Dictionary<string, string[]>();
        foreach (var (campo, mensagens) in problema.Errors)
        {
            if (campo.StartsWith('$'))
            {
                var nome = campo.TrimStart('$', '.');
                erros[nome.Length == 0 ? "corpo" : nome] = nome.Length == 0
                    ? ["O corpo da requisição não é um JSON válido."]
                    : ["Valor em formato inválido para este campo."];
            }
            else if (campo is not ("request" or ""))
            {
                erros[campo] = mensagens;
            }
            // "request" e "" são as chaves que o ASP.NET usa quando o corpo não pôde ser lido;
            // elas só importam se não houver nenhum erro de campo (tratado logo abaixo).
        }

        if (erros.Count == 0)
            erros["corpo"] = ["O corpo da requisição é obrigatório."];

        problema.Errors.Clear();
        foreach (var (campo, mensagens) in erros)
            problema.Errors[campo] = mensagens;

        return new BadRequestObjectResult(problema);
    }
}
