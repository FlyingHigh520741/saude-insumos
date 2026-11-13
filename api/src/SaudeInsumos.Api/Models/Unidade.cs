namespace SaudeInsumos.Api.Models;

/// <summary>Posto de saúde ou ONG onde o cidadão retira os itens.</summary>
public class Unidade
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public TipoUnidade Tipo { get; set; }
    public string Endereco { get; set; } = string.Empty;
    public string Bairro { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Uf { get; set; } = string.Empty;
    public string? Telefone { get; set; }
    public string? HorarioFuncionamento { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public ICollection<Estoque> Estoques { get; set; } = new List<Estoque>();
    public ICollection<Sensor> Sensores { get; set; } = new List<Sensor>();
    public ICollection<Usuario> Gestores { get; set; } = new List<Usuario>();
}
