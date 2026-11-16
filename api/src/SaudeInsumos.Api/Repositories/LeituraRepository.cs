using Microsoft.EntityFrameworkCore;
using SaudeInsumos.Api.Data;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Repositories;

public interface ILeituraRepository
{
    Task<Sensor?> ObterSensorAtivoPelaChaveAsync(string hashDaChave);
    Task RegistrarAsync(Leitura leitura, Alerta? alerta);
}

public class LeituraRepository(AppDbContext db) : ILeituraRepository
{
    /// <summary>O banco guarda só o SHA-256 da chave; a busca é pelo hash.</summary>
    public Task<Sensor?> ObterSensorAtivoPelaChaveAsync(string hashDaChave) =>
        db.Sensores.AsNoTracking().FirstOrDefaultAsync(s => s.ChaveApiHash == hashDaChave && s.Ativo);

    /// <summary>
    /// Grava a leitura e, se houver, o alerta, num único SaveChanges (uma transação):
    /// ou os dois entram no banco, ou nenhum.
    /// </summary>
    public async Task RegistrarAsync(Leitura leitura, Alerta? alerta)
    {
        db.Leituras.Add(leitura);
        if (alerta is not null)
            db.Alertas.Add(alerta);
        await db.SaveChangesAsync();
    }
}
