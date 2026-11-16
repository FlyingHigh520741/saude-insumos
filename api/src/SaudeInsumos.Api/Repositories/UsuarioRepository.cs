using Microsoft.EntityFrameworkCore;
using SaudeInsumos.Api.Data;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Repositories;

// O e-mail é gravado sempre em minúsculas (regra do banco), então a busca é por igualdade.
public class UsuarioRepository(AppDbContext db) : IUsuarioRepository
{
    public Task<List<Usuario>> ListarAsync(PerfilUsuario? perfil)
    {
        var consulta = db.Usuarios.AsNoTracking().AsQueryable();
        if (perfil.HasValue)
            consulta = consulta.Where(u => u.Perfil == perfil.Value);
        return consulta.OrderBy(u => u.Nome).ToListAsync();
    }

    public Task<Usuario?> ObterPorEmailAsync(string email) =>
        db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);

    public Task<Usuario?> ObterPorIdAsync(int id) =>
        db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);

    public Task<bool> ExisteComEmailAsync(string email) =>
        db.Usuarios.AnyAsync(u => u.Email == email);

    public async Task AdicionarAsync(Usuario usuario)
    {
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
    }

    /// <summary>Os alertas que o usuário resolveu ficam, sem o nome dele (ON DELETE SET NULL no banco).</summary>
    public async Task RemoverAsync(Usuario usuario)
    {
        db.Usuarios.Remove(usuario);
        await db.SaveChangesAsync();
    }
}
