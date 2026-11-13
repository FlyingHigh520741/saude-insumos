using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Exceptions;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Repositories;

namespace SaudeInsumos.Api.Services;

public class UnidadeService(IUnidadeRepository repositorio) : IUnidadeService
{
    public async Task<List<UnidadeResponse>> ListarAsync(TipoUnidade? tipo, string? cidade, bool incluirInativas)
    {
        var unidades = await repositorio.ListarAsync(tipo, cidade, incluirInativas);
        return unidades.Select(UnidadeResponse.De).ToList();
    }

    public async Task<UnidadeResponse> ObterAsync(int id) =>
        UnidadeResponse.De(await ObterOuFalharAsync(id));

    public async Task<UnidadeResponse> CriarAsync(UnidadeRequest request)
    {
        var unidade = new Unidade();
        Aplicar(unidade, request);

        if (await repositorio.ExisteComNomeAsync(unidade.Nome, unidade.Cidade))
            throw new ConflitoException($"Já existe a unidade '{unidade.Nome}' em {unidade.Cidade}.");

        await repositorio.AdicionarAsync(unidade);
        return UnidadeResponse.De(unidade);
    }

    public async Task<UnidadeResponse> AtualizarAsync(int id, UnidadeRequest request)
    {
        var unidade = await ObterOuFalharAsync(id);
        Aplicar(unidade, request);

        if (await repositorio.ExisteComNomeAsync(unidade.Nome, unidade.Cidade, ignorarId: id))
            throw new ConflitoException($"Já existe a unidade '{unidade.Nome}' em {unidade.Cidade}.");

        await repositorio.SalvarAlteracoesAsync();
        return UnidadeResponse.De(unidade);
    }

    public async Task RemoverAsync(int id)
    {
        var unidade = await ObterOuFalharAsync(id);

        // Excluir uma unidade com estoque, sensores ou gestores apagaria histórico.
        // Nesse caso a orientação é desativá-la (PUT com "ativo": false).
        if (await repositorio.PossuiVinculosAsync(id))
            throw new ConflitoException(
                "A unidade possui estoque, sensores ou gestores vinculados e não pode ser excluída. " +
                "Desative-a com PUT enviando \"ativo\": false.");

        await repositorio.RemoverAsync(unidade);
    }

    private async Task<Unidade> ObterOuFalharAsync(int id) =>
        await repositorio.ObterPorIdAsync(id)
        ?? throw new NaoEncontradoException($"Unidade {id} não encontrada.");

    /// <summary>Copia os dados do request para a entidade, normalizando espaços e a UF.</summary>
    private static void Aplicar(Unidade unidade, UnidadeRequest request)
    {
        unidade.Nome = request.Nome.Trim();
        unidade.Tipo = request.Tipo!.Value;
        unidade.Endereco = request.Endereco.Trim();
        unidade.Bairro = request.Bairro.Trim();
        unidade.Cidade = request.Cidade.Trim();
        unidade.Uf = request.Uf.Trim().ToUpperInvariant();
        unidade.Telefone = string.IsNullOrWhiteSpace(request.Telefone) ? null : request.Telefone.Trim();
        unidade.HorarioFuncionamento = string.IsNullOrWhiteSpace(request.HorarioFuncionamento)
            ? null
            : request.HorarioFuncionamento.Trim();
        unidade.Ativo = request.Ativo;
    }
}
