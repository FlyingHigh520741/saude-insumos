using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Exceptions;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Repositories;

namespace SaudeInsumos.Api.Services;

public interface IAlertaService
{
    Task<List<AlertaResponse>> ListarAsync(bool incluirResolvidos, Solicitante solicitante);
    Task<AlertaResponse> ResolverAsync(int id, ResolverAlertaRequest request, int usuarioId, Solicitante solicitante);
}

public class AlertaService(IAlertaRepository alertas) : IAlertaService
{
    /// <summary>Admin vê os alertas de todas as unidades; gestor, só os da própria.</summary>
    public async Task<List<AlertaResponse>> ListarAsync(bool incluirResolvidos, Solicitante solicitante)
    {
        // Sem unidade e sem ser admin, não vê nada (nunca "todas as unidades" por engano)
        if (!solicitante.EhAdmin && solicitante.UnidadeId is null)
            throw new AcessoNegadoException("Seu usuário não está vinculado a uma unidade.");

        var unidade = solicitante.EhAdmin ? null : solicitante.UnidadeId;
        var lista = await alertas.ListarAsync(unidade, incluirResolvidos);
        return lista.Select(AlertaResponse.De).ToList();
    }

    public async Task<AlertaResponse> ResolverAsync(
        int id, ResolverAlertaRequest request, int usuarioId, Solicitante solicitante)
    {
        var alerta = await alertas.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Alerta {id} não encontrado.");

        solicitante.GarantirAcessoA(alerta.Sensor.UnidadeId, "Você só pode resolver alertas da sua unidade.");

        if (alerta.Status == StatusAlerta.Resolvido)
            throw new ConflitoException("Este alerta já foi resolvido.");

        alerta.Status = StatusAlerta.Resolvido;
        alerta.ResolvidoEm = DateTime.UtcNow;
        alerta.ResolvidoPorId = usuarioId;
        alerta.Observacao = string.IsNullOrWhiteSpace(request.Observacao) ? null : request.Observacao;

        await alertas.SalvarAlteracoesAsync();

        // Recarrega para trazer o nome de quem resolveu
        return AlertaResponse.De((await alertas.ObterPorIdAsync(id))!);
    }
}
