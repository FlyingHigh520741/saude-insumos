using System.Net;
using System.Net.Http.Json;

namespace SaudeInsumos.Tests.Api;

/// <summary>CRUD de unidades com GET, POST, PUT e DELETE, status HTTP e validação (parte 2).</summary>
[Collection(ColecaoApi.Nome)]
public class UnidadesTests(BancoDeTestes banco)
{
    private static object NovaUnidade(string nome, bool ativo = true) => new
    {
        nome,
        tipo = "POSTO_SAUDE",
        endereco = "Rua dos Testes, 100",
        bairro = "Centro",
        cidade = "São Paulo",
        uf = "SP",
        telefone = "(11) 3000-9999",
        horarioFuncionamento = "Seg a sex, 8h às 17h",
        ativo
    };

    [Fact]
    public async Task Admin_cria_le_edita_e_apaga_uma_unidade()
    {
        using var api = banco.CriarApi();
        var admin = await Http.ClienteLogado(api, Usuarios.Admin);

        // POST: 201 com o id novo e o endereço do recurso
        var criada = await admin.PostAsJsonAsync("/api/unidades", NovaUnidade("UBS Teste Automatizado"));
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        Assert.NotNull(criada.Headers.Location);
        var id = (await Http.LerJson(criada)).GetProperty("id").GetInt32();

        // GET: 200 com os dados gravados
        var lida = await admin.GetAsync($"/api/unidades/{id}");
        Assert.Equal(HttpStatusCode.OK, lida.StatusCode);
        Assert.Equal("UBS Teste Automatizado", (await Http.LerJson(lida)).GetProperty("nome").GetString());

        // PUT: 200 com o nome novo
        var editada = await admin.PutAsJsonAsync($"/api/unidades/{id}", NovaUnidade("UBS Teste Editada"));
        Assert.Equal(HttpStatusCode.OK, editada.StatusCode);
        Assert.Equal("UBS Teste Editada", (await Http.LerJson(editada)).GetProperty("nome").GetString());

        // DELETE: 204, e depois disso a unidade não existe mais
        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/unidades/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/unidades/{id}")).StatusCode);
    }

    [Fact]
    public async Task Criar_unidade_sem_nome_devolve_400_com_a_mensagem_de_validacao()
    {
        using var api = banco.CriarApi();
        var admin = await Http.ClienteLogado(api, Usuarios.Admin);

        var resposta = await admin.PostAsJsonAsync("/api/unidades", NovaUnidade(""));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var erros = (await Http.LerJson(resposta)).GetProperty("errors");
        Assert.Contains("O nome é obrigatório.", erros.GetProperty("nome").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task Unidade_inexistente_devolve_404()
    {
        using var api = banco.CriarApi();
        var admin = await Http.ClienteLogado(api, Usuarios.Admin);

        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/unidades/99999")).StatusCode);
    }

    [Fact]
    public async Task Unidade_inativa_some_da_busca_do_cidadao_mas_aparece_para_o_admin()
    {
        using var api = banco.CriarApi();
        var admin = await Http.ClienteLogado(api, Usuarios.Admin);
        var criada = await admin.PostAsJsonAsync("/api/unidades", NovaUnidade("UBS Teste Inativa", ativo: false));
        var id = (await Http.LerJson(criada)).GetProperty("id").GetInt32();

        var ativas = await Http.LerJson(await admin.GetAsync("/api/unidades"));
        var todas = await Http.LerJson(await admin.GetAsync("/api/unidades?incluirInativas=true"));

        Assert.DoesNotContain(ativas.EnumerateArray(), u => u.GetProperty("id").GetInt32() == id);
        Assert.Contains(todas.EnumerateArray(), u => u.GetProperty("id").GetInt32() == id && !u.GetProperty("ativo").GetBoolean());

        await admin.DeleteAsync($"/api/unidades/{id}");
    }
}
