namespace SaudeInsumos.Api.Services;

/// <summary>
/// Único ponto do código que gera e confere hashes de senha (BCrypt com salt aleatório).
/// </summary>
public static class HashDeSenha
{
    // Custo do BCrypt: cada +1 dobra o tempo do cálculo (e de quem tenta adivinhar a senha).
    // É o mesmo custo do seed.sql (gen_salt('bf', 10)). Se mudar aqui, mude lá também:
    // custos diferentes fazem o login demorar tempos diferentes e isso revela e-mails cadastrados.
    private const int Custo = 10;

    // Hash de uma senha qualquer, conferido quando o e-mail não existe. Assim o login leva
    // o mesmo tempo nos dois casos e não revela, pela demora, quais e-mails têm conta.
    private static readonly string HashFicticio = BCrypt.Net.BCrypt.HashPassword("hash-ficticio", Custo);

    public static string Gerar(string senha) => BCrypt.Net.BCrypt.HashPassword(senha, Custo);

    /// <summary>Confere a senha. Sem hash (usuário inexistente), confere contra o hash fictício e devolve false.</summary>
    public static bool Conferir(string senha, string? hash)
    {
        var confere = BCrypt.Net.BCrypt.Verify(senha, hash ?? HashFicticio);
        return hash is not null && confere;
    }
}
