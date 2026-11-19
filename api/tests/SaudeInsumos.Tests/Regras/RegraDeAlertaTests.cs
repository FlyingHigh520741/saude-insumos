using System.Security.Cryptography;
using System.Text;
using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Exceptions;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Repositories;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Tests.Regras;

/// <summary>
/// Regra de alerta do LeituraService, sem banco: os repositórios são trocados por versões em memória.
/// </summary>
public class RegraDeAlertaTests
{
    private const string Chave = "chave-da-geladeira";

    private readonly RepositorioDeAlertasEmMemoria alertas = new();
    private readonly RepositorioDeLeiturasEmMemoria leituras;

    public RegraDeAlertaTests()
    {
        var geladeira = new Sensor
        {
            Id = 1, Codigo = "GEL-TESTE", Tipo = TipoSensor.Temperatura,
            LimiteMinimo = 2.0m, LimiteMaximo = 8.0m,
            ChaveApiHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Chave)))
        };
        leituras = new RepositorioDeLeiturasEmMemoria(geladeira, alertas);
    }

    private LeituraService Servico() => new(leituras, alertas);

    private Task<LeituraResponse> Enviar(decimal valor) =>
        Servico().RegistrarAsync(Chave, new LeituraRequest { Valor = valor });

    [Theory]
    [InlineData(2.0)]   // no limite mínimo ainda é seguro
    [InlineData(5.0)]
    [InlineData(8.0)]   // no limite máximo ainda é seguro
    public async Task Leitura_dentro_da_faixa_nao_abre_alerta(decimal valor)
    {
        var resposta = await Enviar(valor);

        Assert.True(resposta.DentroDaFaixa);
        Assert.False(resposta.NovoAlerta);
        Assert.Empty(alertas.Todos);
        Assert.Single(leituras.Gravadas);
    }

    [Theory]
    [InlineData(8.01, TipoAlerta.AcimaDoLimite)]
    [InlineData(1.99, TipoAlerta.AbaixoDoLimite)]
    public async Task Leitura_fora_da_faixa_abre_alerta_do_tipo_certo(decimal valor, TipoAlerta tipoEsperado)
    {
        var resposta = await Enviar(valor);

        Assert.False(resposta.DentroDaFaixa);
        Assert.True(resposta.NovoAlerta);
        var alerta = Assert.Single(alertas.Todos);
        Assert.Equal(tipoEsperado, alerta.Tipo);
        Assert.Equal(StatusAlerta.Aberto, alerta.Status);
    }

    [Fact]
    public async Task Leituras_seguidas_fora_da_faixa_geram_um_alerta_so()
    {
        var primeira = await Enviar(9.5m);
        var segunda = await Enviar(10.0m);
        var terceira = await Enviar(11.0m);

        Assert.Single(alertas.Todos);
        Assert.Equal(3, leituras.Gravadas.Count);   // as leituras continuam sendo gravadas
        Assert.False(segunda.NovoAlerta);
        Assert.False(terceira.NovoAlerta);
        Assert.Equal(primeira.AlertaAbertoId, terceira.AlertaAbertoId);
    }

    [Fact]
    public async Task Depois_de_resolvido_nova_leitura_fora_da_faixa_abre_outro_alerta()
    {
        await Enviar(9.5m);
        alertas.Todos[0].Status = StatusAlerta.Resolvido;

        var resposta = await Enviar(9.5m);

        Assert.True(resposta.NovoAlerta);
        Assert.Equal(2, alertas.Todos.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("chave-errada")]
    public async Task Sem_chave_ou_com_chave_errada_a_leitura_e_recusada(string? chave)
    {
        await Assert.ThrowsAsync<NaoAutorizadoException>(() =>
            Servico().RegistrarAsync(chave, new LeituraRequest { Valor = 5 }));

        Assert.Empty(leituras.Gravadas);
    }

    /// <summary>Como o repositório real, grava a leitura e o alerta (se houver) juntos.</summary>
    private sealed class RepositorioDeLeiturasEmMemoria(Sensor sensor, RepositorioDeAlertasEmMemoria alertas) : ILeituraRepository
    {
        public List<Leitura> Gravadas { get; } = [];

        public Task<Sensor?> ObterSensorAtivoPelaChaveAsync(string hashDaChave) =>
            Task.FromResult(hashDaChave == sensor.ChaveApiHash && sensor.Ativo ? sensor : null);

        public Task RegistrarAsync(Leitura leitura, Alerta? alerta)
        {
            leitura.Id = Gravadas.Count + 1;
            Gravadas.Add(leitura);
            if (alerta is not null)
                alertas.Registrar(alerta);
            return Task.CompletedTask;
        }
    }

    private sealed class RepositorioDeAlertasEmMemoria : IAlertaRepository
    {
        public List<Alerta> Todos { get; } = [];

        public void Registrar(Alerta alerta)
        {
            alerta.Id = Todos.Count + 1;
            Todos.Add(alerta);
        }

        public Task<Alerta?> ObterAbertoDoSensorAsync(int sensorId) =>
            Task.FromResult(Todos.FirstOrDefault(a => a.SensorId == sensorId && a.Status == StatusAlerta.Aberto));

        public Task<List<Alerta>> ListarAsync(int? unidadeId, bool incluirResolvidos) => Task.FromResult(Todos);
        public Task<Alerta?> ObterPorIdAsync(int id) => Task.FromResult(Todos.FirstOrDefault(a => a.Id == id));
        public Task SalvarAlteracoesAsync() => Task.CompletedTask;
    }
}
