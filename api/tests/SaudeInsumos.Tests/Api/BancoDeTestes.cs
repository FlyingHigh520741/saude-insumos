using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace SaudeInsumos.Tests.Api;

/// <summary>
/// Prepara um banco só para os testes, <c>saude_insumos_testes</c>, recriado do zero com os mesmos
/// <c>database/schema.sql</c> e <c>database/seed.sql</c> do README. O banco de desenvolvimento
/// (<c>saude_insumos</c>) não é tocado.
///
/// O servidor e a senha do PostgreSQL vêm da mesma configuração da API (user-secrets
/// <c>ConnectionStrings:Default</c>, ou a variável de ambiente <c>ConnectionStrings__Default</c>);
/// só o nome do banco é trocado.
/// </summary>
public sealed class BancoDeTestes : IDisposable
{
    public const string NomeDoBanco = "saude_insumos_testes";

    public string StringDeConexao { get; }

    public BancoDeTestes()
    {
        var configuracao = new ConfigurationBuilder()
            .AddUserSecrets(typeof(Program).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var original = configuracao.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "String de conexão não configurada. Configure a API como no README (seção 2, user-secrets) " +
                "antes de rodar os testes.");

        StringDeConexao = new NpgsqlConnectionStringBuilder(original) { Database = NomeDoBanco }.ConnectionString;
        RecriarBanco(original);

        // A API lê a string de conexão ao iniciar. Variável de ambiente tem prioridade sobre o user-secrets,
        // então toda API criada pelos testes aponta para o banco de testes.
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", StringDeConexao);
    }

    /// <summary>
    /// Sobe a API em memória (sem abrir porta), apontando para o banco de testes.
    /// Cada teste cria a sua: assim o limite de 5 tentativas de login por minuto começa zerado em cada um.
    /// </summary>
    public WebApplicationFactory<Program> CriarApi() => new();

    private void RecriarBanco(string original)
    {
        // Conecta no banco "postgres" (sempre existe) para apagar e criar o banco de testes
        var administrativa = new NpgsqlConnectionStringBuilder(original) { Database = "postgres" }.ConnectionString;
        using (var conexao = new NpgsqlConnection(administrativa))
        {
            conexao.Open();
            Executar(conexao, $"DROP DATABASE IF EXISTS {NomeDoBanco} WITH (FORCE)");
            Executar(conexao, $"CREATE DATABASE {NomeDoBanco} ENCODING 'UTF8' TEMPLATE template0");
        }

        var pastaDoBanco = Path.Combine(PastaDoRepositorio(), "database");
        using (var conexao = new NpgsqlConnection(StringDeConexao))
        {
            conexao.Open();
            Executar(conexao, File.ReadAllText(Path.Combine(pastaDoBanco, "schema.sql")));
            Executar(conexao, File.ReadAllText(Path.Combine(pastaDoBanco, "seed.sql")));
        }
    }

    /// <summary>Executa um SELECT que devolve um valor só (para conferir o que ficou gravado).</summary>
    public object? ConsultarValor(string sql, params (string Nome, object Valor)[] parametros)
    {
        using var conexao = new NpgsqlConnection(StringDeConexao);
        conexao.Open();
        using var comando = new NpgsqlCommand(sql, conexao);
        foreach (var (nome, valor) in parametros)
            comando.Parameters.AddWithValue(nome, valor);
        return comando.ExecuteScalar();
    }

    private static void Executar(NpgsqlConnection conexao, string sql)
    {
        using var comando = new NpgsqlCommand(sql, conexao);
        comando.ExecuteNonQuery();
    }

    /// <summary>Sobe a partir da pasta do binário até achar database/schema.sql.</summary>
    private static string PastaDoRepositorio()
    {
        for (var pasta = new DirectoryInfo(AppContext.BaseDirectory); pasta is not null; pasta = pasta.Parent)
        {
            if (File.Exists(Path.Combine(pasta.FullName, "database", "schema.sql")))
                return pasta.FullName;
        }
        throw new DirectoryNotFoundException("Não encontrei database/schema.sql subindo a partir de " + AppContext.BaseDirectory);
    }

    public void Dispose() => Environment.SetEnvironmentVariable("ConnectionStrings__Default", null);
}

/// <summary>
/// Todos os testes de API ficam na mesma coleção: usam o mesmo banco e rodam um de cada vez,
/// para que um teste não veja no meio do caminho os dados que outro está alterando.
/// </summary>
[CollectionDefinition(Nome)]
public class ColecaoApi : ICollectionFixture<BancoDeTestes>
{
    public const string Nome = "API";
}

/// <summary>Usuários de demonstração do seed.sql (senha Senha@123 para todos).</summary>
public static class Usuarios
{
    public const string Senha = "Senha@123";
    public const string Admin = "admin@saudeinsumos.org";
    public const string GestorUbs1 = "gestor.ubs@saudeinsumos.org";
    public const string GestorOng = "gestor.ong@saudeinsumos.org";
    public const string Cidada = "maria@email.com";
}

/// <summary>Atalhos para as chamadas que se repetem nos testes.</summary>
public static class Http
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<HttpResponseMessage> Login(HttpClient cliente, string email, string senha = Usuarios.Senha) =>
        await cliente.PostAsJsonAsync("/api/auth/login", new { email, senha });

    /// <summary>Faz login e devolve um cliente que já envia o token em todas as chamadas.</summary>
    public static async Task<HttpClient> ClienteLogado(WebApplicationFactory<Program> api, string email)
    {
        var cliente = api.CreateClient();
        var resposta = await Login(cliente, email);
        resposta.EnsureSuccessStatusCode();
        var corpo = await LerJson(resposta);
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", corpo.GetProperty("token").GetString());
        return cliente;
    }

    public static async Task<JsonElement> LerJson(HttpResponseMessage resposta) =>
        JsonDocument.Parse(await resposta.Content.ReadAsStringAsync()).RootElement.Clone();
}
