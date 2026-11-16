using Microsoft.EntityFrameworkCore;
using SaudeInsumos.Api.Data;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Repositories;

public interface IAlertaRepository
{
    Task<Alerta?> ObterAbertoDoSensorAsync(int sensorId);
    Task<List<Alerta>> ListarAsync(int? unidadeId, bool incluirResolvidos);
    Task<Alerta?> ObterPorIdAsync(int id);
    Task SalvarAlteracoesAsync();
}

public class AlertaRepository(AppDbContext db) : IAlertaRepository
{
    public Task<Alerta?> ObterAbertoDoSensorAsync(int sensorId) =>
        db.Alertas.AsNoTracking().FirstOrDefaultAsync(a => a.SensorId == sensorId && a.Status == StatusAlerta.Aberto);

    /// <summary>Abertos primeiro, mais recentes antes. unidadeId nulo traz todas as unidades.</summary>
    public Task<List<Alerta>> ListarAsync(int? unidadeId, bool incluirResolvidos)
    {
        var consulta = ComDetalhes().AsNoTracking();
        if (unidadeId.HasValue)
            consulta = consulta.Where(a => a.Sensor.UnidadeId == unidadeId.Value);
        if (!incluirResolvidos)
            consulta = consulta.Where(a => a.Status == StatusAlerta.Aberto);

        return consulta
            .OrderBy(a => a.Status)               // no banco é texto: 'ABERTO' vem antes de 'RESOLVIDO'
            .ThenByDescending(a => a.AbertoEm)
            .ToListAsync();
    }

    public Task<Alerta?> ObterPorIdAsync(int id) =>
        ComDetalhes().FirstOrDefaultAsync(a => a.Id == id);

    public Task SalvarAlteracoesAsync() => db.SaveChangesAsync();

    /// <summary>Alerta com sensor, unidade, leitura e quem resolveu: tudo o que a resposta mostra.</summary>
    private IQueryable<Alerta> ComDetalhes() =>
        db.Alertas
            .Include(a => a.Sensor).ThenInclude(s => s.Unidade)
            .Include(a => a.Leitura)
            .Include(a => a.ResolvidoPor);
}
