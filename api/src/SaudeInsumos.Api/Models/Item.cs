namespace SaudeInsumos.Api.Models;

/// <summary>O que o cidadão procura: medicamento, cesta básica, alimento ou item de higiene.</summary>
public class Item
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public CategoriaItem Categoria { get; set; }
    public string UnidadeMedida { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public bool RequerRefrigeracao { get; set; }
    public bool Ativo { get; set; } = true;

    public ICollection<Estoque> Estoques { get; set; } = new List<Estoque>();
}
