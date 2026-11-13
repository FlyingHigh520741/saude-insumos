using Microsoft.EntityFrameworkCore;
using SaudeInsumos.Api.Data;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Repositories;

public class UnidadeRepository(AppDbContext db) : IUnidadeRepository
{
    public Task<List<Unidade>> ListarAsync(TipoUnidade? tipo, string? cidade, bool incluirInativas)
    {
        var consulta = db.Unidades.AsNoTracking().AsQueryable();

        if (!incluirInativas)
            consulta = consulta.Where(u => u.Ativo);
        if (tipo.HasValue)
            consulta = consulta.Where(u => u.Tipo == tipo.Value);
        if (!string.IsNullOrWhiteSpace(cidade))
            consulta = consulta.Where(u => u.Cidade.ToLower() == cidade.Trim().ToLower());

        return consulta.OrderBy(u => u.Nome).ToListAsync();
    }

    public Task<Unidade?> ObterPorIdAsync(int id) =>
        db.Unidades.FirstOrDefaultAsync(u => u.Id == id);

    public Task<bool> ExisteComNomeAsync(string nome, string cidade, int? ignorarId = null) =>
        db.Unidades.AnyAsync(u =>
            u.Nome.ToLower() == nome.ToLower()
            && u.Cidade.ToLower() == cidade.ToLower()
            && (ignorarId == null || u.Id != ignorarId));

    public async Task<bool> PossuiVinculosAsync(int id) =>
        await db.Estoques.AnyAsync(e => e.UnidadeId == id)
        || await db.Sensores.AnyAsync(s => s.UnidadeId == id)
        || await db.Usuarios.AnyAsync(u => u.UnidadeId == id);

    public async Task AdicionarAsync(Unidade unidade)
    {
        db.Unidades.Add(unidade);
        await db.SaveChangesAsync();
    }

    public Task SalvarAlteracoesAsync() => db.SaveChangesAsync();

    public async Task RemoverAsync(Unidade unidade)
    {
        db.Unidades.Remove(unidade);
        await db.SaveChangesAsync();
    }
}
