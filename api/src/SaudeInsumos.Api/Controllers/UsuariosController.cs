using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Infrastructure;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Api.Controllers;

/// <summary>Gestão de usuários. Só o admin acessa.</summary>
[ApiController]
[Authorize(Roles = Perfis.Admin)]
[Route("api/usuarios")]
[Produces("application/json")]
public class UsuariosController(IUsuarioService service) : ControllerBase
{
    /// <summary>Lista os usuários, com filtro opcional por perfil.</summary>
    /// <param name="perfil">CIDADAO, GESTOR ou ADMIN.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UsuarioResponse>>> Listar([FromQuery] PerfilUsuario? perfil) =>
        Ok(await service.ListarAsync(perfil));

    /// <summary>Busca um usuário pelo id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioResponse>> Obter(int id) =>
        Ok(await service.ObterAsync(id));

    /// <summary>Cadastra um usuário de qualquer perfil. Gestor precisa de unidadeId.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UsuarioResponse>> Criar([FromBody] NovoUsuarioRequest request)
    {
        var criado = await service.CriarAsync(request);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    /// <summary>Remove um usuário. O admin não pode remover a própria conta (409).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Remover(int id)
    {
        await service.RemoverAsync(id, User.Id());
        return NoContent();
    }
}
