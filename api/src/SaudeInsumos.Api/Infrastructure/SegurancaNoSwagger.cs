using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SaudeInsumos.Api.Infrastructure;

/// <summary>
/// Mostra no Swagger o cadeado e as respostas 401/403 só nas rotas que exigem token.
/// Rotas com [AllowAnonymous] (cadastro e login) ficam sem cadeado.
/// </summary>
public class SegurancaNoSwagger : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadados = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        if (metadados.OfType<IAllowAnonymous>().Any())
            return;

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
        });

        operation.Responses ??= new OpenApiResponses();
        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Sem token, ou token inválido ou expirado" });

        var exigePerfil = metadados.OfType<IAuthorizeData>().Any(a => !string.IsNullOrEmpty(a.Roles));
        if (exigePerfil)
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "O perfil do usuário não tem permissão" });
    }
}
