using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Infrastructure;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Api.Controllers;

/// <summary>Postos de saúde e ONGs onde o cidadão retira medicamentos e cestas.</summary>
// Leitura: qualquer usuário logado. Cadastro, edição e exclusão: só ADMIN.
[ApiController]
[Authorize]
[Route("api/unidades")]
[Produces("application/json")]
public class UnidadesController(IUnidadeService service) : ControllerBase
{
    /// <summary>Lista as unidades, com filtros opcionais.</summary>
    /// <param name="tipo">POSTO_SAUDE ou ONG.</param>
    /// <param name="cidade">Nome exato da cidade, sem diferenciar maiúsculas.</param>
    /// <param name="incluirInativas">Inclui unidades desativadas.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UnidadeResponse>>> Listar(
        [FromQuery] TipoUnidade? tipo, [FromQuery] string? cidade, [FromQuery] bool incluirInativas = false) =>
        Ok(await service.ListarAsync(tipo, cidade, incluirInativas));

    /// <summary>Busca uma unidade pelo id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UnidadeResponse>> Obter(int id) =>
        Ok(await service.ObterAsync(id));

    /// <summary>Cadastra uma unidade.</summary>
    [HttpPost]
    [Authorize(Roles = Perfis.Admin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UnidadeResponse>> Criar([FromBody] UnidadeRequest request)
    {
        var criada = await service.CriarAsync(request);
        return CreatedAtAction(nameof(Obter), new { id = criada.Id }, criada);
    }

    /// <summary>Atualiza todos os dados de uma unidade.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Perfis.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UnidadeResponse>> Atualizar(int id, [FromBody] UnidadeRequest request) =>
        Ok(await service.AtualizarAsync(id, request));

    /// <summary>Exclui uma unidade sem vínculos. Com vínculos, devolve 409 e a orientação de desativar.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Perfis.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Remover(int id)
    {
        await service.RemoverAsync(id);
        return NoContent();
    }
}
