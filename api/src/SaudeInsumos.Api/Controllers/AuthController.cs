using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Api.Controllers;

/// <summary>Cadastro, login e dados do usuário logado.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController(IAuthService service) : ControllerBase
{
    /// <summary>Cria a conta de um cidadão.</summary>
    /// <remarks>A senha é guardada só como hash BCrypt. Gestores e administradores são cadastrados pelo admin.</remarks>
    [HttpPost("registrar")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UsuarioResponse>> Registrar([FromBody] RegistroRequest request)
    {
        var usuario = await service.RegistrarAsync(request);
        return CreatedAtAction(nameof(UsuarioLogado), null, usuario);
    }

    /// <summary>Faz login e devolve o token de acesso (JWT).</summary>
    /// <remarks>
    /// Envie o token nas próximas requisições no cabeçalho <c>Authorization: Bearer {token}</c>.
    /// No Swagger, clique em <b>Authorize</b> e cole só o token.
    /// </remarks>
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request) =>
        Ok(await service.EntrarAsync(request));

    /// <summary>Dados do usuário dono do token.</summary>
    [HttpGet("eu")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsuarioResponse>> UsuarioLogado()
    {
        var id = int.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value);
        return Ok(await service.ObterUsuarioLogadoAsync(id));
    }
}
