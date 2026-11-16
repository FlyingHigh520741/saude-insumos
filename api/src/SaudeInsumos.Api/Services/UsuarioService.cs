using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Exceptions;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Repositories;

namespace SaudeInsumos.Api.Services;

public interface IUsuarioService
{
    Task<List<UsuarioResponse>> ListarAsync(PerfilUsuario? perfil);
    Task<UsuarioResponse> ObterAsync(int id);
    Task<UsuarioResponse> CriarAsync(NovoUsuarioRequest request);
    Task RemoverAsync(int id, int solicitanteId);
}

/// <summary>Gestão de usuários pelo admin. É a única forma de criar gestores e admins.</summary>
public class UsuarioService(IUsuarioRepository usuarios, IUnidadeRepository unidades) : IUsuarioService
{
    public async Task<List<UsuarioResponse>> ListarAsync(PerfilUsuario? perfil)
    {
        var lista = await usuarios.ListarAsync(perfil);
        return lista.Select(UsuarioResponse.De).ToList();
    }

    public async Task<UsuarioResponse> ObterAsync(int id) =>
        UsuarioResponse.De(await usuarios.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Usuário {id} não encontrado."));

    public async Task<UsuarioResponse> CriarAsync(NovoUsuarioRequest request)
    {
        var perfil = request.Perfil!.Value;

        // A mesma regra do CHECK ck_usuario_gestor_unidade do banco, com mensagens claras
        if (perfil == PerfilUsuario.Gestor && request.UnidadeId is null)
            throw new DadosInvalidosException("O gestor precisa estar vinculado a uma unidade (unidadeId).");
        if (perfil != PerfilUsuario.Gestor && request.UnidadeId is not null)
            throw new DadosInvalidosException("Só o perfil GESTOR é vinculado a uma unidade. Deixe unidadeId vazio.");
        if (request.UnidadeId is int unidadeId && await unidades.ObterPorIdAsync(unidadeId) is null)
            throw new DadosInvalidosException($"A unidade {unidadeId} não existe.");

        var email = request.Email.ToLowerInvariant();
        if (await usuarios.ExisteComEmailAsync(email))
            throw new ConflitoException("Já existe uma conta com este e-mail.");

        var usuario = new Usuario
        {
            Nome = request.Nome,
            Email = email,
            SenhaHash = HashDeSenha.Gerar(request.Senha),
            Perfil = perfil,
            UnidadeId = request.UnidadeId
        };

        await usuarios.AdicionarAsync(usuario);
        return UsuarioResponse.De(usuario);
    }

    public async Task RemoverAsync(int id, int solicitanteId)
    {
        // Impede o admin de se apagar por engano e deixar o sistema sem administrador
        if (id == solicitanteId)
            throw new ConflitoException("Você não pode remover a própria conta.");

        var usuario = await usuarios.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Usuário {id} não encontrado.");

        await usuarios.RemoverAsync(usuario);
    }
}
