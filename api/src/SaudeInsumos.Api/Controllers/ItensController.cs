using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Infrastructure;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Api.Controllers;

/// <summary>Medicamentos, cestas básicas, alimentos e itens de higiene.</summary>
// Leitura: qualquer usuário logado. Cadastro, edição e exclusão: só ADMIN.
[ApiController]
[Authorize]
[Route("api/itens")]
[Produces("application/json")]
public class ItensController(IItemService service) : ControllerBase
{
    /// <summary>Lista os itens, com filtros opcionais.</summary>
    /// <param name="categoria">MEDICAMENTO, CESTA_BASICA, ALIMENTO ou HIGIENE.</param>
    /// <param name="busca">Parte do nome, sem diferenciar maiúsculas (ex.: "insulina").</param>
    /// <param name="incluirInativos">Inclui itens desativados.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ItemResponse>>> Listar(
        [FromQuery] CategoriaItem? categoria, [FromQuery] string? busca, [FromQuery] bool incluirInativos = false) =>
        Ok(await service.ListarAsync(categoria, busca, incluirInativos));

    /// <summary>Busca um item pelo id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemResponse>> Obter(int id) =>
        Ok(await service.ObterAsync(id));

    /// <summary>Cadastra um item.</summary>
    [HttpPost]
    [Authorize(Roles = Perfis.Admin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ItemResponse>> Criar([FromBody] ItemRequest request)
    {
        var criado = await service.CriarAsync(request);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    /// <summary>Atualiza todos os dados de um item.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Perfis.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ItemResponse>> Atualizar(int id, [FromBody] ItemRequest request) =>
        Ok(await service.AtualizarAsync(id, request));

    /// <summary>Exclui um item que não está em nenhum estoque. Caso contrário, devolve 409.</summary>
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
