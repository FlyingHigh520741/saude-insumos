using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SaudeInsumos.Api.Infrastructure;

/// <summary>
/// Permite usar na query string os mesmos valores de enum do JSON e do banco
/// (ex.: ?categoria=CESTA_BASICA). O binder padrão do ASP.NET só aceita "CestaBasica".
/// </summary>
public class SnakeCaseEnumModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var tipo = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
        var vemDoCorpo = context.BindingInfo.BindingSource == BindingSource.Body;
        return tipo.IsEnum && !vemDoCorpo ? new SnakeCaseEnumModelBinder(tipo) : null;
    }
}

public class SnakeCaseEnumModelBinder(Type tipoEnum) : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext context)
    {
        var valor = context.ValueProvider.GetValue(context.ModelName).FirstValue;
        if (string.IsNullOrWhiteSpace(valor))
            return Task.CompletedTask; // filtro não informado: o parâmetro fica nulo

        // "CESTA_BASICA" -> "CESTABASICA", que casa com CestaBasica ignorando maiúsculas.
        // Números são recusados para não aceitar valores como "?categoria=1".
        var normalizado = valor.Trim().Replace("_", string.Empty);
        if (!normalizado.All(char.IsDigit)
            && Enum.TryParse(tipoEnum, normalizado, ignoreCase: true, out var resultado))
        {
            context.Result = ModelBindingResult.Success(resultado);
            return Task.CompletedTask;
        }

        var aceitos = Enum.GetNames(tipoEnum).Select(JsonNamingPolicy.SnakeCaseUpper.ConvertName);
        context.ModelState.TryAddModelError(context.ModelName,
            $"Valor '{valor}' inválido. Valores aceitos: {string.Join(", ", aceitos)}.");
        return Task.CompletedTask;
    }
}
