using System.Net;
using System.Net.Http.Json;

namespace SaudeInsumos.Tests.Api;

/// <summary>Leituras dos sensores, regra de alerta e resolução pelo gestor (parte 6, IoT ligado à API).</summary>
[Collection(ColecaoApi.Nome)]
public class LeiturasTests(BancoDeTestes banco)
{
    // Geladeira de vacinas da UBS 1 (faixa 2 a 8 °C). No seed ela não tem alerta aberto.
    private const string Sensor = "UBS01-GEL-TEMP";

    private static HttpRequestMessage Leitura(decimal valor, string? chave)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/leituras") { Content = JsonContent.Create(new { valor }) };
        if (chave is not null)
            requisicao.Headers.Add("X-Chave-Dispositivo", chave);
        return requisicao;
    }

    [Fact]
    public async Task Leitura_sem_chave_ou_com_chave_errada_devolve_401()
    {
        using var api = banco.CriarApi();
        var sensor = api.CreateClient();

        var semChave = await sensor.SendAsync(Leitura(5, chave: null));
        var chaveErrada = await sensor.SendAsync(Leitura(5, chave: "dev-SENSOR-QUE-NAO-EXISTE"));

        Assert.Equal(HttpStatusCode.Unauthorized, semChave.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, chaveErrada.StatusCode);
    }

    [Fact]
    public async Task Leitura_com_valor_impossivel_devolve_400()
    {
        using var api = banco.CriarApi();

        var resposta = await api.CreateClient().SendAsync(Leitura(500, "dev-" + Sensor));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Leitura_fora_da_faixa_abre_um_alerta_sem_duplicar_e_o_gestor_resolve()
    {
        using var api = banco.CriarApi();
        var sensor = api.CreateClient();
        var gestor = await Http.ClienteLogado(api, Usuarios.GestorUbs1);

        // Dentro da faixa: grava, sem alerta
        var normal = await Http.LerJson(await sensor.SendAsync(Leitura(5.0m, "dev-" + Sensor)));
        Assert.True(normal.GetProperty("dentroDaFaixa").GetBoolean());
        Assert.False(normal.GetProperty("novoAlerta").GetBoolean());

        // 1ª leitura acima de 8 °C: abre o alerta
        var primeira = await sensor.SendAsync(Leitura(9.9m, "dev-" + Sensor));
        Assert.Equal(HttpStatusCode.Created, primeira.StatusCode);
        var corpo = await Http.LerJson(primeira);
        Assert.False(corpo.GetProperty("dentroDaFaixa").GetBoolean());
        Assert.True(corpo.GetProperty("novoAlerta").GetBoolean());
        var alertaId = corpo.GetProperty("alertaAbertoId").GetInt32();

        // 2ª leitura fora da faixa: não abre outro, aponta para o mesmo
        var segunda = await Http.LerJson(await sensor.SendAsync(Leitura(10.4m, "dev-" + Sensor)));
        Assert.False(segunda.GetProperty("novoAlerta").GetBoolean());
        Assert.Equal(alertaId, segunda.GetProperty("alertaAbertoId").GetInt32());

        // O gestor vê o alerta com o valor lido e o tipo certo
        var alertas = await Http.LerJson(await gestor.GetAsync("/api/alertas"));
        var alerta = alertas.EnumerateArray().Single(a => a.GetProperty("id").GetInt32() == alertaId);
        Assert.Equal("ACIMA_DO_LIMITE", alerta.GetProperty("tipo").GetString());
        Assert.Equal(9.9m, alerta.GetProperty("valorLido").GetDecimal());

        // Resolve: 200; resolver de novo: 409
        var resolvido = await gestor.PutAsJsonAsync($"/api/alertas/{alertaId}/resolver", new { });
        Assert.Equal(HttpStatusCode.OK, resolvido.StatusCode);
        Assert.Equal("RESOLVIDO", (await Http.LerJson(resolvido)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await gestor.PutAsJsonAsync($"/api/alertas/{alertaId}/resolver", new { })).StatusCode);

        // Depois de resolvido, nova leitura fora da faixa abre um alerta novo
        var depois = await Http.LerJson(await sensor.SendAsync(Leitura(1.0m, "dev-" + Sensor)));
        Assert.True(depois.GetProperty("novoAlerta").GetBoolean());
        Assert.NotEqual(alertaId, depois.GetProperty("alertaAbertoId").GetInt32());

        // Limpeza: deixa o sensor sem alerta aberto para a próxima execução
        await gestor.PutAsJsonAsync($"/api/alertas/{depois.GetProperty("alertaAbertoId").GetInt32()}/resolver", new { });
    }

    [Fact]
    public async Task Gestor_nao_resolve_alerta_de_outra_unidade_e_cidada_nao_ve_alertas()
    {
        using var api = banco.CriarApi();
        var gestorOng = await Http.ClienteLogado(api, Usuarios.GestorOng);
        var cidada = await Http.ClienteLogado(api, Usuarios.Cidada);

        // O seed deixa aberto o alerta da geladeira da UBS 2 (sensor UBS02-GEL-TEMP)
        var admin = await Http.ClienteLogado(api, Usuarios.Admin);
        var alertas = await Http.LerJson(await admin.GetAsync("/api/alertas"));
        var daUbs2 = alertas.EnumerateArray().First(a => a.GetProperty("unidadeId").GetInt32() == 2).GetProperty("id").GetInt32();

        Assert.Equal(HttpStatusCode.Forbidden, (await gestorOng.PutAsJsonAsync($"/api/alertas/{daUbs2}/resolver", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cidada.GetAsync("/api/alertas")).StatusCode);
    }
}
