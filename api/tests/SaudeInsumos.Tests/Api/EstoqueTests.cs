using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace SaudeInsumos.Tests.Api;

/// <summary>Consulta de disponibilidade e atualização do estoque, com as regras por perfil (partes 2 e 5).</summary>
[Collection(ColecaoApi.Nome)]
public class EstoqueTests(BancoDeTestes banco)
{
    /// <summary>Id do estoque de um item numa unidade, lido pela própria API.</summary>
    private static async Task<JsonElement> Estoque(HttpClient cliente, int unidadeId, string itemNome)
    {
        var detalhe = await Http.LerJson(await cliente.GetAsync($"/api/unidades/{unidadeId}/disponibilidade"));
        return detalhe.GetProperty("itens").EnumerateArray().First(e => e.GetProperty("itemNome").GetString() == itemNome);
    }

    [Fact]
    public async Task Busca_por_insulina_traz_so_as_unidades_que_tem_o_item()
    {
        using var api = banco.CriarApi();
        var cidada = await Http.ClienteLogado(api, Usuarios.Cidada);

        var resposta = await cidada.GetAsync("/api/disponibilidade?busca=insulina");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var unidades = (await Http.LerJson(resposta)).EnumerateArray().ToList();
        Assert.Single(unidades);
        Assert.Equal("UBS Vila Esperança", unidades[0].GetProperty("unidadeNome").GetString());
        Assert.All(unidades[0].GetProperty("itens").EnumerateArray(),
            item => Assert.Contains("Insulina", item.GetProperty("itemNome").GetString()));
    }

    [Fact]
    public async Task Busca_sem_resultado_devolve_lista_vazia()
    {
        using var api = banco.CriarApi();
        var cidada = await Http.ClienteLogado(api, Usuarios.Cidada);

        var resposta = await cidada.GetAsync("/api/disponibilidade?busca=xyzabc");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(0, (await Http.LerJson(resposta)).GetArrayLength());
    }

    [Fact]
    public async Task Gestor_atualiza_o_estoque_da_propria_unidade_e_a_situacao_e_recalculada()
    {
        using var api = banco.CriarApi();
        var gestor = await Http.ClienteLogado(api, Usuarios.GestorUbs1);
        var dipirona = await Estoque(gestor, 1, "Dipirona 500 mg");
        var id = dipirona.GetProperty("id").GetInt32();
        var quantidadeOriginal = dipirona.GetProperty("quantidade").GetInt32();
        var minimo = dipirona.GetProperty("quantidadeMinima").GetInt32();

        var zerado = await gestor.PatchAsJsonAsync($"/api/estoques/{id}", new { quantidade = 0 });
        var baixo = await gestor.PatchAsJsonAsync($"/api/estoques/{id}", new { quantidade = minimo });
        var normal = await gestor.PatchAsJsonAsync($"/api/estoques/{id}", new { quantidade = quantidadeOriginal });

        Assert.Equal(HttpStatusCode.OK, zerado.StatusCode);
        Assert.Equal("EM_FALTA", (await Http.LerJson(zerado)).GetProperty("situacao").GetString());
        Assert.Equal("BAIXO", (await Http.LerJson(baixo)).GetProperty("situacao").GetString());
        Assert.Equal("DISPONIVEL", (await Http.LerJson(normal)).GetProperty("situacao").GetString());
    }

    [Fact]
    public async Task Quantidade_negativa_devolve_400()
    {
        using var api = banco.CriarApi();
        var gestor = await Http.ClienteLogado(api, Usuarios.GestorUbs1);
        var id = (await Estoque(gestor, 1, "Dipirona 500 mg")).GetProperty("id").GetInt32();

        var resposta = await gestor.PatchAsJsonAsync($"/api/estoques/{id}", new { quantidade = -5 });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("A quantidade deve estar entre 0 e 1.000.000.", await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Gestor_nao_altera_o_estoque_de_outra_unidade()
    {
        using var api = banco.CriarApi();
        var gestor = await Http.ClienteLogado(api, Usuarios.GestorUbs1);
        var daUbs2 = await Http.LerJson(await gestor.GetAsync("/api/unidades/2/disponibilidade"));
        var id = daUbs2.GetProperty("itens")[0].GetProperty("id").GetInt32();

        var resposta = await gestor.PatchAsJsonAsync($"/api/estoques/{id}", new { quantidade = 1 });

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Cidada_nao_altera_estoque_nem_cria_unidade()
    {
        using var api = banco.CriarApi();
        var cidada = await Http.ClienteLogado(api, Usuarios.Cidada);
        var id = (await Estoque(cidada, 1, "Dipirona 500 mg")).GetProperty("id").GetInt32();

        var estoque = await cidada.PatchAsJsonAsync($"/api/estoques/{id}", new { quantidade = 1 });
        var unidade = await cidada.PostAsJsonAsync("/api/unidades", new { nome = "Tentativa da cidadã" });

        Assert.Equal(HttpStatusCode.Forbidden, estoque.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, unidade.StatusCode);
    }
}
