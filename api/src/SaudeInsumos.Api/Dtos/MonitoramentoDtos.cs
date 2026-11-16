using System.ComponentModel.DataAnnotations;
using SaudeInsumos.Api.Models;

namespace SaudeInsumos.Api.Dtos;

/// <summary>Medição enviada por um sensor.</summary>
public class LeituraRequest
{
    /// <summary>Temperatura em °C ou umidade relativa em %, conforme o tipo do sensor.</summary>
    /// <example>9.4</example>
    [Required(ErrorMessage = "O valor é obrigatório.")]
    [Range(-100, 200, ErrorMessage = "Valor fora do que um sensor de temperatura ou umidade consegue medir (-100 a 200).")]
    public decimal? Valor { get; init; }
}

/// <summary>Resultado de uma leitura: se está dentro da faixa e se abriu alerta.</summary>
/// <param name="Id">Id da leitura gravada.</param>
/// <param name="Sensor">Código do sensor que enviou.</param>
/// <param name="Valor">Valor lido.</param>
/// <param name="LimiteMinimo">Início da faixa segura do sensor.</param>
/// <param name="LimiteMaximo">Fim da faixa segura do sensor.</param>
/// <param name="DentroDaFaixa">Falso quando o valor saiu da faixa segura.</param>
/// <param name="AlertaAbertoId">Alerta em aberto deste sensor (novo ou já existente), se houver.</param>
/// <param name="NovoAlerta">Verdadeiro quando esta leitura abriu o alerta.</param>
/// <param name="RegistradoEm">Quando a leitura foi gravada (UTC).</param>
public record LeituraResponse(
    long Id,
    string Sensor,
    decimal Valor,
    decimal LimiteMinimo,
    decimal LimiteMaximo,
    bool DentroDaFaixa,
    int? AlertaAbertoId,
    bool NovoAlerta,
    DateTime RegistradoEm);

/// <summary>O que o gestor anotou ao resolver o alerta.</summary>
public class ResolverAlertaRequest
{
    /// <example>Porta da geladeira mal fechada. Vacinas conferidas e mantidas.</example>
    [StringLength(300, ErrorMessage = "A observação deve ter no máximo 300 caracteres.")]
    public string? Observacao { get; init => field = value?.Trim(); }
}

/// <summary>Ocorrência aberta quando uma leitura saiu da faixa segura.</summary>
/// <param name="Id">Id do alerta.</param>
/// <param name="Status">ABERTO ou RESOLVIDO.</param>
/// <param name="Tipo">ACIMA_DO_LIMITE ou ABAIXO_DO_LIMITE.</param>
/// <param name="Sensor">Sensor, local e faixa segura.</param>
/// <param name="ValorLido">Valor da leitura que abriu o alerta.</param>
/// <param name="AbertoEm">Quando o alerta foi aberto (UTC).</param>
/// <param name="ResolvidoEm">Quando foi resolvido (UTC), se já foi.</param>
/// <param name="ResolvidoPor">Nome de quem resolveu.</param>
/// <param name="Observacao">O que foi feito.</param>
public record AlertaResponse(
    int Id,
    StatusAlerta Status,
    TipoAlerta Tipo,
    SensorResumo Sensor,
    decimal ValorLido,
    DateTime AbertoEm,
    DateTime? ResolvidoEm,
    string? ResolvidoPor,
    string? Observacao)
{
    public static AlertaResponse De(Alerta a) => new(
        a.Id, a.Status, a.Tipo, SensorResumo.De(a.Sensor), a.Leitura.Valor,
        a.AbertoEm, a.ResolvidoEm, a.ResolvidoPor?.Nome, a.Observacao);
}

/// <summary>Sensor, onde fica e qual a faixa segura.</summary>
public record SensorResumo(
    int Id, string Codigo, TipoSensor Tipo, string Local,
    decimal LimiteMinimo, decimal LimiteMaximo, int UnidadeId, string Unidade)
{
    public static SensorResumo De(Sensor s) => new(
        s.Id, s.Codigo, s.Tipo, s.Local, s.LimiteMinimo, s.LimiteMaximo, s.UnidadeId, s.Unidade.Nome);
}
