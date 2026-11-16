using SaudeInsumos.Api.Exceptions;

namespace SaudeInsumos.Api.Services;

/// <summary>Quem está pedindo a operação. O controller monta a partir do token.</summary>
/// <param name="EhAdmin">Admin age sobre qualquer unidade.</param>
/// <param name="UnidadeId">Unidade do gestor. Nulo para admin e cidadão.</param>
public record Solicitante(bool EhAdmin, int? UnidadeId)
{
    /// <summary>Regra única para estoque e alertas: admin age em qualquer unidade; gestor, só na própria.</summary>
    public void GarantirAcessoA(int unidadeId, string mensagem)
    {
        if (!EhAdmin && UnidadeId != unidadeId)
            throw new AcessoNegadoException(mensagem);
    }
}
