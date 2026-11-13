namespace SaudeInsumos.Api.Models;

/// <summary>Ocorrência aberta quando uma leitura sai da faixa segura do sensor.</summary>
public class Alerta
{
    public int Id { get; set; }
    public int SensorId { get; set; }
    public long LeituraId { get; set; }
    public TipoAlerta Tipo { get; set; }
    public StatusAlerta Status { get; set; } = StatusAlerta.Aberto;
    public DateTime AbertoEm { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvidoEm { get; set; }
    public int? ResolvidoPorId { get; set; }
    public string? Observacao { get; set; }

    public Sensor Sensor { get; set; } = null!;
    public Leitura Leitura { get; set; } = null!;
    public Usuario? ResolvidoPor { get; set; }
}
