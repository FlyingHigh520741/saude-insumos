using System.Security.Cryptography;
using System.Text;
using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Exceptions;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Repositories;

namespace SaudeInsumos.Api.Services;

public interface ILeituraService
{
    Task<LeituraResponse> RegistrarAsync(string? chaveDoDispositivo, LeituraRequest request);
}

/// <summary>
/// Recebe as leituras dos sensores e aplica a regra de alerta:
/// leitura fora da faixa segura abre um alerta, a menos que o sensor já tenha um em aberto.
/// </summary>
public class LeituraService(ILeituraRepository leituras, IAlertaRepository alertas) : ILeituraService
{
    public async Task<LeituraResponse> RegistrarAsync(string? chaveDoDispositivo, LeituraRequest request)
    {
        // 1. Identifica o sensor pela chave. Chave errada ou ausente: 401, sem dizer qual sensor existe.
        if (string.IsNullOrWhiteSpace(chaveDoDispositivo))
            throw new NaoAutorizadoException("Envie a chave do dispositivo no cabeçalho X-Chave-Dispositivo.");

        var sensor = await leituras.ObterSensorAtivoPelaChaveAsync(Sha256(chaveDoDispositivo))
            ?? throw new NaoAutorizadoException("Chave de dispositivo inválida.");

        // 2. Monta a leitura e confere a faixa segura
        var leitura = new Leitura { SensorId = sensor.Id, Valor = request.Valor!.Value, RegistradoEm = DateTime.UtcNow };
        TipoAlerta? foraDaFaixa =
            leitura.Valor > sensor.LimiteMaximo ? TipoAlerta.AcimaDoLimite
            : leitura.Valor < sensor.LimiteMinimo ? TipoAlerta.AbaixoDoLimite
            : null;

        // 3. Fora da faixa: abre alerta só se o sensor ainda não tiver um em aberto.
        //    Assim 10 leituras seguidas fora da faixa geram 1 alerta, não 10.
        var alertaJaAberto = await alertas.ObterAbertoDoSensorAsync(sensor.Id);
        Alerta? novoAlerta = null;
        if (foraDaFaixa is TipoAlerta tipo && alertaJaAberto is null)
        {
            novoAlerta = new Alerta
            {
                SensorId = sensor.Id,
                Leitura = leitura,           // o EF preenche o leitura_id depois de gravar a leitura
                Tipo = tipo,
                AbertoEm = leitura.RegistradoEm
            };
        }

        await leituras.RegistrarAsync(leitura, novoAlerta);

        return new LeituraResponse(
            leitura.Id,
            sensor.Codigo,
            leitura.Valor,
            sensor.LimiteMinimo,
            sensor.LimiteMaximo,
            DentroDaFaixa: foraDaFaixa is null,
            AlertaAbertoId: novoAlerta?.Id ?? alertaJaAberto?.Id,
            NovoAlerta: novoAlerta is not null,
            leitura.RegistradoEm);
    }

    /// <summary>Mesmo cálculo do seed.sql: encode(sha256(chave), 'hex').</summary>
    private static string Sha256(string texto) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
}
