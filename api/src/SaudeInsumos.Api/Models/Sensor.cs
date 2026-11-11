namespace SaudeInsumos.Api.Models;

/// <summary>Dispositivo IoT que monitora temperatura ou umidade de um local de armazenamento.</summary>
public class Sensor
{
    public int Id { get; set; }
    public int UnidadeId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public TipoSensor Tipo { get; set; }
    public string Local { get; set; } = string.Empty;
    public decimal LimiteMinimo { get; set; }
    public decimal LimiteMaximo { get; set; }

    /// <summary>SHA-256 (hex) da chave do dispositivo. A chave em si nunca é gravada.</summary>
    public string ChaveApiHash { get; set; } = string.Empty;

    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public Unidade Unidade { get; set; } = null!;
    public ICollection<Leitura> Leituras { get; set; } = new List<Leitura>();
    public ICollection<Alerta> Alertas { get; set; } = new List<Alerta>();
}
