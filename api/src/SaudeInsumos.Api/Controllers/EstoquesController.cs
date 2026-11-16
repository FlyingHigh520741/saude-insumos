using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Infrastructure;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Api.Controllers;

/// <summary>Disponibilidade para o cidadão e gestão do estoque pelo gestor.</summary>
// Consultar: qualquer usuário logado. Alterar: gestor da própria unidade ou admin.
[ApiController]
[Authorize]
[Produces("application/json")]
public class EstoquesController(IEstoqueService service) : ControllerBase
{
    /// <summary>Onde encontrar um item: as unidades e o que cada uma tem disponível agora.</summary>
    /// <remarks>
    /// Sem <c>busca</c>: todas as unidades ativas, cada uma com os itens que tem (quantidade maior que zero).
    /// Com <c>busca</c>: só as unidades que têm o item procurado, com mais quantidade primeiro.
    /// </remarks>
    /// <param name="busca">Parte do nome do item, sem diferenciar maiúsculas (ex.: "insulina").</param>
    [HttpGet("api/disponibilidade")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DisponibilidadeResponse>>> Disponibilidade([FromQuery] string? busca) =>
        Ok(await service.BuscarDisponibilidadeAsync(busca));

    /// <summary>Uma unidade com o estoque completo, inclusive o que está em falta.</summary>
    [HttpGet("api/unidades/{unidadeId:int}/disponibilidade")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DetalheUnidadeResponse>> DaUnidade(int unidadeId) =>
        Ok(await service.DetalharUnidadeAsync(unidadeId));

    /// <summary>Coloca no estoque de uma unidade um item que ela ainda não tinha.</summary>
    /// <remarks>Gestor só na própria unidade (outra devolve 403). Item que já está no estoque devolve 409.</remarks>
    [HttpPost("api/estoques")]
    [Authorize(Roles = Perfis.GestorOuAdmin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EstoqueResponse>> Adicionar([FromBody] NovoEstoqueRequest request)
    {
        var criado = await service.AdicionarAsync(request, Solicitante());
        return Created($"/api/unidades/{criado.UnidadeId}/disponibilidade", criado);
    }

    /// <summary>Atualiza a quantidade de um item no estoque.</summary>
    /// <remarks>
    /// PATCH porque altera só parte do registro: a quantidade e, se enviada, a quantidade mínima.
    /// Gestor só altera a própria unidade (outra devolve 403). Admin altera qualquer uma.
    /// </remarks>
    [HttpPatch("api/estoques/{id:int}")]
    [Authorize(Roles = Perfis.GestorOuAdmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EstoqueResponse>> Atualizar(int id, [FromBody] AtualizarEstoqueRequest request) =>
        Ok(await service.AtualizarAsync(id, request, Solicitante()));

    /// <summary>Tira um item do estoque da unidade. O item continua no catálogo.</summary>
    /// <remarks>Gestor só na própria unidade (outra devolve 403).</remarks>
    [HttpDelete("api/estoques/{id:int}")]
    [Authorize(Roles = Perfis.GestorOuAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remover(int id)
    {
        await service.RemoverAsync(id, Solicitante());
        return NoContent();
    }

    private Solicitante Solicitante() => new(User.EhAdmin(), User.UnidadeId());
}
