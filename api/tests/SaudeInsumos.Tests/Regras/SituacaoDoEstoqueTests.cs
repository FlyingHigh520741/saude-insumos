using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Tests.Regras;

/// <summary>Situação do estoque que o cidadão vê: em falta, baixo ou disponível.</summary>
public class SituacaoDoEstoqueTests
{
    [Theory]
    [InlineData(0, 10, SituacaoEstoque.EmFalta)]
    [InlineData(1, 10, SituacaoEstoque.Baixo)]
    [InlineData(10, 10, SituacaoEstoque.Baixo)]       // igual ao mínimo ainda é baixo
    [InlineData(11, 10, SituacaoEstoque.Disponivel)]
    [InlineData(0, 0, SituacaoEstoque.EmFalta)]       // sem mínimo, zero continua em falta
    [InlineData(1, 0, SituacaoEstoque.Disponivel)]
    public void Situacao_depende_da_quantidade_e_do_minimo(int quantidade, int minimo, SituacaoEstoque esperada)
    {
        var estoque = new Estoque { Quantidade = quantidade, QuantidadeMinima = minimo };

        Assert.Equal(esperada, estoque.Situacao());
    }
}

/// <summary>Senhas guardadas só como hash BCrypt (parte 5, login seguro).</summary>
public class HashDeSenhaTests
{
    [Fact]
    public void Hash_nao_contem_a_senha_e_confere_so_com_a_senha_certa()
    {
        var hash = HashDeSenha.Gerar("Senha@123");

        Assert.DoesNotContain("Senha@123", hash);
        Assert.StartsWith("$2", hash);
        Assert.True(HashDeSenha.Conferir("Senha@123", hash));
        Assert.False(HashDeSenha.Conferir("senha@123", hash));
    }

    [Fact]
    public void A_mesma_senha_gera_hashes_diferentes_por_causa_do_salt()
    {
        Assert.NotEqual(HashDeSenha.Gerar("Senha@123"), HashDeSenha.Gerar("Senha@123"));
    }

    [Fact]
    public void Usuario_inexistente_nunca_confere()
    {
        Assert.False(HashDeSenha.Conferir("hash-ficticio", null));
    }
}
