using Microsoft.EntityFrameworkCore;
using SaudeInsumos.Api.Data;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Repositories;

public class ItemRepository(AppDbContext db) : IItemRepository
{
    public Task<List<Item>> ListarAsync(CategoriaItem? categoria, string? busca, bool incluirInativos)
    {
        var consulta = db.Itens.AsNoTracking().AsQueryable();

        if (!incluirInativos)
            consulta = consulta.Where(i => i.Ativo);
        if (categoria.HasValue)
            consulta = consulta.Where(i => i.Categoria == categoria.Value);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            // O termo vai como parâmetro da consulta (nunca concatenado no SQL).
            // Escapamos os curingas do LIKE para que "%" e "_" sejam buscados literalmente.
            var termo = busca.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
            consulta = consulta.Where(i => EF.Functions.ILike(i.Nome, $"%{termo}%"));
        }

        return consulta.OrderBy(i => i.Nome).ToListAsync();
    }

    public Task<Item?> ObterPorIdAsync(int id) =>
        db.Itens.FirstOrDefaultAsync(i => i.Id == id);

    public Task<bool> ExisteComNomeAsync(string nome, int? ignorarId = null) =>
        db.Itens.AnyAsync(i =>
            i.Nome.ToLower() == nome.ToLower() && (ignorarId == null || i.Id != ignorarId));

    public Task<bool> PossuiEstoqueAsync(int id) =>
        db.Estoques.AnyAsync(e => e.ItemId == id);

    public async Task AdicionarAsync(Item item)
    {
        db.Itens.Add(item);
        await db.SaveChangesAsync();
    }

    public Task SalvarAlteracoesAsync() => db.SaveChangesAsync();

    public async Task RemoverAsync(Item item)
    {
        db.Itens.Remove(item);
        await db.SaveChangesAsync();
    }
}
