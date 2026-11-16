using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Infrastructure;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Api.Controllers;

/// <summary>Disponibilidade para o cidadão e atualização do estoque pelo gestor.</summary>
// Consultar: qualquer usuário logado. Alterar: gestor da própria unidade ou admin.
[ApiController]
[Authorize]
[Produces("application/json")]
public class EstoquesController(IEstoqueService service) : ControllerBase
{
    private const string GestorOuAdmin = Perfis.Gestor + "," + Perfis.Admin;

    /// <summary>Onde encontrar um item: unidades que o têm, com situação e hora da última atualização.</summary>
    /// <remarks>Ordem: disponível, baixo e por último em falta; com mais quantidade primeiro.</remarks>
    /// <param name="item">Parte do nome do item, sem diferenciar maiúsculas (ex.: "insulina").</param>
    [HttpGet("api/disponibilidade")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<DisponibilidadeResponse>>> Disponibilidade(
        [FromQuery, Required(ErrorMessage = "Informe o item procurado (?item=...)."),
         MinLength(2, ErrorMessage = "Digite pelo menos 2 letras do item.")] string item) =>
        Ok(await service.BuscarDisponibilidadeAsync(item));

    /// <summary>Estoque completo de uma unidade.</summary>
    [HttpGet("api/unidades/{unidadeId:int}/estoque")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<EstoqueResponse>>> DaUnidade(int unidadeId) =>
        Ok(await service.ListarPorUnidadeAsync(unidadeId));

    /// <summary>Atualiza a quantidade de um item no estoque.</summary>
    /// <remarks>Gestor só altera a própria unidade (outra unidade devolve 403). Admin altera qualquer uma.</remarks>
    [HttpPut("api/estoques/{id:int}")]
    [Authorize(Roles = GestorOuAdmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EstoqueResponse>> Atualizar(int id, [FromBody] AtualizarEstoqueRequest request) =>
        Ok(await service.AtualizarAsync(id, request, Solicitante()));

    /// <summary>Coloca no estoque da unidade um item que ela ainda não tinha.</summary>
    /// <remarks>Gestor só na própria unidade. Item que já está no estoque devolve 409.</remarks>
    [HttpPost("api/unidades/{unidadeId:int}/estoque")]
    [Authorize(Roles = GestorOuAdmin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EstoqueResponse>> Adicionar(int unidadeId, [FromBody] NovoEstoqueRequest request)
    {
        var criado = await service.AdicionarAsync(unidadeId, request, Solicitante());
        return Created($"/api/unidades/{unidadeId}/estoque", criado);
    }

    private Solicitante Solicitante() => new(User.EhAdmin(), User.UnidadeId());
}
