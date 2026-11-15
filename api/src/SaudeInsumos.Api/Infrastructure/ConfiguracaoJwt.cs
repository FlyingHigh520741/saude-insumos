namespace SaudeInsumos.Api.Infrastructure;

/// <summary>
/// Configuração do token JWT, lida da seção "Jwt".
/// Emissor, público e validade ficam no appsettings.json. A chave de assinatura é
/// segredo: vem do user-secrets (Jwt:Chave) e nunca entra no repositório.
/// </summary>
public class ConfiguracaoJwt
{
    public const string Secao = "Jwt";

    /// <summary>Quem emite o token (esta API).</summary>
    public string Emissor { get; init; } = string.Empty;

    /// <summary>Para quem o token é emitido (o app).</summary>
    public string Publico { get; init; } = string.Empty;

    /// <summary>Por quantos minutos o token vale depois do login.</summary>
    public int ValidadeMinutos { get; init; } = 120;

    /// <summary>Chave secreta HMAC-SHA256, com no mínimo 32 caracteres.</summary>
    public string Chave { get; init; } = string.Empty;
}
