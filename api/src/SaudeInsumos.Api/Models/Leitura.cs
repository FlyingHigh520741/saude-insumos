namespace SaudeInsumos.Api.Models;

/// <summary>Medição enviada por um sensor.</summary>
public class Leitura
{
    public long Id { get; set; }
    public int SensorId { get; set; }
    public decimal Valor { get; set; }
    public DateTime RegistradoEm { get; set; } = DateTime.UtcNow;

    public Sensor Sensor { get; set; } = null!;
    public Alerta? Alerta { get; set; }
}
