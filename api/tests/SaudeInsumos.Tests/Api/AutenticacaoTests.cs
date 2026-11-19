using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SaudeInsumos.Tests.Api;

/// <summary>Login, cadastro e proteção das rotas (partes 2 e 5 da entrega).</summary>
[Collection(ColecaoApi.Nome)]
public class AutenticacaoTests(BancoDeTestes banco)
{
    [Fact]
    public async Task Login_com_senha_certa_devolve_token_e_perfil()
    {
        using var api = banco.CriarApi();
        var resposta = await Http.Login(api.CreateClient(), Usuarios.Admin);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await Http.LerJson(resposta);
        Assert.False(string.IsNullOrWhiteSpace(corpo.GetProperty("token").GetString()));
        Assert.Equal("ADMIN", corpo.GetProperty("usuario").GetProperty("perfil").GetString());
    }

    [Fact]
    public async Task Login_com_senha_errada_devolve_401_sem_token()
    {
        using var api = banco.CriarApi();
        var resposta = await Http.Login(api.CreateClient(), Usuarios.Admin, "SenhaErrada@1");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        var corpo = await Http.LerJson(resposta);
        Assert.False(corpo.TryGetProperty("token", out _));
    }

    [Fact]
    public async Task Login_com_email_inexistente_devolve_a_mesma_resposta_da_senha_errada()
    {
        // Não pode revelar quais e-mails têm conta
        using var api = banco.CriarApi();
        var cliente = api.CreateClient();

        var senhaErrada = await Http.LerJson(await Http.Login(cliente, Usuarios.Admin, "SenhaErrada@1"));
        var emailInexistente = await Http.Login(cliente, "ninguem@exemplo.com", "SenhaErrada@1");

        Assert.Equal(HttpStatusCode.Unauthorized, emailInexistente.StatusCode);
        Assert.Equal(senhaErrada.GetProperty("detail").GetString(),
                     (await Http.LerJson(emailInexistente)).GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("/api/unidades")]
    [InlineData("/api/disponibilidade")]
    [InlineData("/api/alertas")]
    public async Task Rota_protegida_sem_token_devolve_401(string rota)
    {
        using var api = banco.CriarApi();
        var resposta = await api.CreateClient().GetAsync(rota);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Token_adulterado_devolve_401()
    {
        using var api = banco.CriarApi();
        var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "eyJhbGciOiJIUzI1NiJ9.e30.assinatura-falsa");

        var resposta = await cliente.GetAsync("/api/unidades");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Cadastro_cria_cidadao_e_grava_so_o_hash_da_senha()
    {
        using var api = banco.CriarApi();
        var email = $"joana.{Guid.NewGuid():N}@teste.com";
        const string senha = "MinhaSenha@2026";

        var resposta = await api.CreateClient().PostAsJsonAsync("/api/auth/registrar",
            new { nome = "Joana Teste", email, senha });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var corpo = await Http.LerJson(resposta);
        Assert.Equal("CIDADAO", corpo.GetProperty("perfil").GetString());

        // No banco fica um hash BCrypt ($2...), nunca a senha
        var hash = (string?)banco.ConsultarValor("SELECT senha_hash FROM usuario WHERE email = @email", ("email", email));
        Assert.NotNull(hash);
        Assert.NotEqual(senha, hash);
        Assert.StartsWith("$2", hash);
    }

    [Fact]
    public async Task Cadastro_com_email_ja_usado_devolve_409()
    {
        using var api = banco.CriarApi();

        var resposta = await api.CreateClient().PostAsJsonAsync("/api/auth/registrar",
            new { nome = "Outra Maria", email = Usuarios.Cidada, senha = "OutraSenha@1" });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
    }

    [Fact]
    public async Task Cadastro_com_senha_curta_devolve_400_com_a_mensagem()
    {
        using var api = banco.CriarApi();

        var resposta = await api.CreateClient().PostAsJsonAsync("/api/auth/registrar",
            new { nome = "Senha Curta", email = "curta@teste.com", senha = "123" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("A senha deve ter entre 8 e 64 caracteres.", await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Sexta_tentativa_de_login_no_mesmo_minuto_devolve_429()
    {
        using var api = banco.CriarApi();
        var cliente = api.CreateClient();

        for (var i = 1; i <= 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await Http.Login(cliente, Usuarios.Admin, "SenhaErrada@1")).StatusCode);

        // Mesmo com a senha certa: o limite vale para qualquer tentativa
        var sexta = await Http.Login(cliente, Usuarios.Admin);

        Assert.Equal(HttpStatusCode.TooManyRequests, sexta.StatusCode);
        Assert.True(sexta.Headers.Contains("Retry-After"));
    }
}
