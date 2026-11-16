using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Infrastructure;
using SaudeInsumos.Api.Models;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Api.Controllers;

/// <summary>Alertas abertos quando um sensor sai da faixa segura.</summary>
// Gestor vê e resolve os alertas da própria unidade; admin, de todas.
[ApiController]
[Authorize(Roles = Perfis.GestorOuAdmin)]
[Route("api/alertas")]
[Produces("application/json")]
public class AlertasController(IAlertaService service) : ControllerBase
{
    /// <summary>Lista os alertas em aberto, os mais recentes primeiro.</summary>
    /// <remarks>Por padrão vêm só os que ainda pedem ação. O histórico vem com <c>incluirResolvidos=true</c>.</remarks>
    /// <param name="incluirResolvidos">Inclui os alertas já resolvidos, depois dos abertos.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AlertaResponse>>> Listar([FromQuery] bool incluirResolvidos = false) =>
        Ok(await service.ListarAsync(incluirResolvidos, Solicitante()));

    /// <summary>Marca o alerta como resolvido, com o que foi feito.</summary>
    [HttpPut("{id:int}/resolver")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AlertaResponse>> Resolver(int id, [FromBody] ResolverAlertaRequest request) =>
        Ok(await service.ResolverAsync(id, request, User.Id(), Solicitante()));

    private Solicitante Solicitante() => new(User.EhAdmin(), User.UnidadeId());
}
