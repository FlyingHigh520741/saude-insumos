using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaudeInsumos.Api.Dtos;
using SaudeInsumos.Api.Services;

namespace SaudeInsumos.Api.Controllers;

/// <summary>Leituras enviadas pelos sensores (simulador IoT).</summary>
[ApiController]
[Route("api/leituras")]
[Produces("application/json")]
public class LeiturasController(ILeituraService service) : ControllerBase
{
    /// <summary>Registra a leitura de um sensor e abre alerta se ela sair da faixa segura.</summary>
    /// <remarks>
    /// Não usa login de usuário: o sensor se identifica pela própria chave, no cabeçalho
    /// <c>X-Chave-Dispositivo</c>. Chaves de demonstração: <c>dev-</c> + código do sensor
    /// (ex.: <c>dev-UBS01-GEL-TEMP</c>). Leituras seguidas fora da faixa não duplicam o alerta em aberto.
    /// </remarks>
    /// <param name="chave">Chave do dispositivo.</param>
    /// <param name="request">Valor medido.</param>
    // [AllowAnonymous] dispensa o token JWT; quem autentica aqui é a chave do dispositivo (no service)
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LeituraResponse>> Registrar(
        [FromHeader(Name = "X-Chave-Dispositivo")] string? chave,
        [FromBody] LeituraRequest request)
    {
        var leitura = await service.RegistrarAsync(chave, request);
        return StatusCode(StatusCodes.Status201Created, leitura);
    }
}
