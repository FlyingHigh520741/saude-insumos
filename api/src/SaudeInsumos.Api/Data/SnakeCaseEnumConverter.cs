using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace SaudeInsumos.Api.Data;

/// <summary>
/// Grava um enum como texto em MAIÚSCULAS_COM_UNDERLINE (PostoSaude &lt;-&gt; "POSTO_SAUDE"),
/// o mesmo formato usado nos CHECKs do schema.sql e no JSON da API.
/// </summary>
public class SnakeCaseEnumConverter<TEnum> : ValueConverter<TEnum, string>
    where TEnum : struct, Enum
{
    private static readonly Dictionary<string, TEnum> PorTexto =
        Enum.GetValues<TEnum>().ToDictionary(ParaTexto);

    public SnakeCaseEnumConverter() : base(v => ParaTexto(v), v => ParaEnum(v)) { }

    public static string ParaTexto(TEnum valor) =>
        JsonNamingPolicy.SnakeCaseUpper.ConvertName(valor.ToString());

    public static TEnum ParaEnum(string texto) => PorTexto[texto];
}
