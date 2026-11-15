using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Exceptions;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Repositories;

namespace SaudeInsumos.Api.Services;

public class AuthService(IUsuarioRepository repositorio, IGeradorDeToken geradorDeToken) : IAuthService
{
    // Custo do BCrypt: cada +1 dobra o tempo para calcular o hash (e para quem tenta adivinhar a senha).
    private const int CustoBcrypt = 11;

    // Hash de uma senha qualquer, conferido quando o e-mail não existe. Assim o login leva
    // o mesmo tempo nos dois casos e não revela, pela demora, quais e-mails têm conta.
    private static readonly string HashFicticio = BCrypt.Net.BCrypt.HashPassword("hash-ficticio", CustoBcrypt);

    private const string CredenciaisInvalidas = "E-mail ou senha inválidos.";

    /// <summary>Cria a conta de um cidadão. Gestores e administradores são criados pelo admin.</summary>
    public async Task<UsuarioResponse> RegistrarAsync(RegistroRequest request)
    {
        var email = request.Email.ToLowerInvariant();

        if (await repositorio.ExisteComEmailAsync(email))
            throw new ConflitoException("Já existe uma conta com este e-mail.");

        var usuario = new Usuario
        {
            Nome = request.Nome,
            Email = email,
            // BCrypt gera um salt aleatório e o guarda dentro do próprio hash
            SenhaHash = BCrypt.Net.BCrypt.HashPassword(request.Senha, CustoBcrypt),
            Perfil = PerfilUsuario.Cidadao
        };

        await repositorio.AdicionarAsync(usuario);
        return UsuarioResponse.De(usuario);
    }

    public async Task<LoginResponse> EntrarAsync(LoginRequest request)
    {
        var usuario = await repositorio.ObterPorEmailAsync(request.Email.ToLowerInvariant());

        // Confere a senha sempre, mesmo sem usuário (ver HashFicticio)
        var senhaConfere = BCrypt.Net.BCrypt.Verify(request.Senha, usuario?.SenhaHash ?? HashFicticio);

        // A mesma mensagem para e-mail inexistente, senha errada e conta desativada
        if (usuario is null || !senhaConfere || !usuario.Ativo)
            throw new NaoAutorizadoException(CredenciaisInvalidas);

        var token = geradorDeToken.Gerar(usuario);
        return new LoginResponse(token.Token, token.ExpiraEm, UsuarioResponse.De(usuario));
    }

    public async Task<UsuarioResponse> ObterUsuarioLogadoAsync(int id)
    {
        // O token pode continuar válido depois que a conta foi desativada: aqui isso é barrado.
        var usuario = await repositorio.ObterPorIdAsync(id);
        if (usuario is null || !usuario.Ativo)
            throw new NaoAutorizadoException("Sessão inválida. Faça login novamente.");

        return UsuarioResponse.De(usuario);
    }
}
