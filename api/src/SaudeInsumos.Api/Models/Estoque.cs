namespace SaudeInsumos.Api.Models;

/// <summary>Quantidade de um item em uma unidade.</summary>
public class Estoque
{
    public int Id { get; set; }
    public int UnidadeId { get; set; }
    public int ItemId { get; set; }
    public int Quantidade { get; set; }
    public int QuantidadeMinima { get; set; }
    public DateTime AtualizadoEm { get; set; } = DateTime.UtcNow;

    public Unidade Unidade { get; set; } = null!;
    public Item Item { get; set; } = null!;

    /// <summary>
    /// Situação calculada na hora, nunca gravada (assim não fica desatualizada).
    /// Mesma regra do database/consultas.sql: 0 = em falta; até o mínimo = baixo.
    /// </summary>
    public SituacaoEstoque Situacao() =>
        Quantidade == 0 ? SituacaoEstoque.EmFalta
        : Quantidade <= QuantidadeMinima ? SituacaoEstoque.Baixo
        : SituacaoEstoque.Disponivel;
}
