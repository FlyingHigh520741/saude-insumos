using Microsoft.EntityFrameworkCore;
using SaudeInsumos.Api.Data;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Repositories;

public interface IEstoqueRepository
{
    Task<List<Estoque>> ListarDisponiveisAsync(string? busca);
    Task<List<Estoque>> ListarPorUnidadeAsync(int unidadeId);
    Task<Estoque?> ObterPorIdAsync(int id);
    Task<bool> ExisteAsync(int unidadeId, int itemId);
    Task AdicionarAsync(Estoque estoque);
    Task RemoverAsync(Estoque estoque);
    Task SalvarAlteracoesAsync();
}

public class EstoqueRepository(AppDbContext db) : IEstoqueRepository
{
    /// <summary>
    /// Estoques com quantidade maior que zero, de itens ativos em unidades ativas, com unidade e
    /// item carregados. Com busca, só os itens cujo nome contém o termo.
    /// </summary>
    public Task<List<Estoque>> ListarDisponiveisAsync(string? busca)
    {
        var consulta = db.Estoques.AsNoTracking()
            .Include(e => e.Unidade)
            .Include(e => e.Item)
            .Where(e => e.Quantidade > 0 && e.Unidade.Ativo && e.Item.Ativo);

        if (busca is not null)
        {
            var padrao = BuscaPorTexto.Contem(busca);
            consulta = consulta.Where(e => EF.Functions.ILike(e.Item.Nome, padrao));
        }

        return consulta.ToListAsync();
    }

    public Task<List<Estoque>> ListarPorUnidadeAsync(int unidadeId) =>
        db.Estoques.AsNoTracking()
            .Include(e => e.Item)
            .Where(e => e.UnidadeId == unidadeId)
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

    public async Task RemoverAsync(Estoque estoque)
    {
        db.Estoques.Remove(estoque);
        await db.SaveChangesAsync();
    }

    public Task SalvarAlteracoesAsync() => db.SaveChangesAsync();
}
