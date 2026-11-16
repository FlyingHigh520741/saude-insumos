using Microsoft.EntityFrameworkCore;
using SaudeInsumos.Api.Data;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Repositories;

public interface IEstoqueRepository
{
    Task<List<Estoque>> BuscarDisponibilidadeAsync(string item);
    Task<List<Estoque>> ListarPorUnidadeAsync(int unidadeId);
    Task<Estoque?> ObterPorIdAsync(int id);
    Task<bool> ExisteAsync(int unidadeId, int itemId);
    Task AdicionarAsync(Estoque estoque);
    Task SalvarAlteracoesAsync();
}

public class EstoqueRepository(AppDbContext db) : IEstoqueRepository
{
    /// <summary>Estoques do item procurado em unidades ativas, com unidade e item carregados.</summary>
    public Task<List<Estoque>> BuscarDisponibilidadeAsync(string item)
    {
        var padrao = BuscaPorTexto.Contem(item);
        return db.Estoques.AsNoTracking()
            .Include(e => e.Unidade)
            .Include(e => e.Item)
            .Where(e => e.Unidade.Ativo && e.Item.Ativo && EF.Functions.ILike(e.Item.Nome, padrao))
            .ToListAsync();
    }

    public Task<List<Estoque>> ListarPorUnidadeAsync(int unidadeId) =>
        db.Estoques.AsNoTracking()
            .Include(e => e.Item)
            .Where(e => e.UnidadeId == unidadeId)
            .OrderBy(e => e.Item.Nome)
            .ToListAsync();

    public Task<Estoque?> ObterPorIdAsync(int id) =>
        db.Estoques.Include(e => e.Item).FirstOrDefaultAsync(e => e.Id == id);

    public Task<bool> ExisteAsync(int unidadeId, int itemId) =>
        db.Estoques.AnyAsync(e => e.UnidadeId == unidadeId && e.ItemId == itemId);

    public async Task AdicionarAsync(Estoque estoque)
    {
        db.Estoques.Add(estoque);
        await db.SaveChangesAsync();
    }

    public Task SalvarAlteracoesAsync() => db.SaveChangesAsync();
}
