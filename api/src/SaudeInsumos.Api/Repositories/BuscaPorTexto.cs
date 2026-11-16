namespace SaudeInsumos.Api.Repositories;

/// <summary>Monta o padrão de busca "contém" para o ILIKE do PostgreSQL.</summary>
public static class BuscaPorTexto
{
    /// <summary>
    /// O termo vai como parâmetro da consulta (nunca concatenado no SQL, o que evita SQL injection).
    /// Os curingas do LIKE são escapados para que "%" e "_" sejam buscados literalmente.
    /// </summary>
    public static string Contem(string termo) =>
        "%" + termo.Trim().Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_") + "%";
}
