using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Services;

namespace AgendaDeAtendimentos.Controllers;

[ApiController]
[Route("api/agendamentos")]
[Authorize]
[Produces("application/json")]
public class AgendamentoController : ControllerBase
{
    private readonly IAgendamentoService _service;

    public AgendamentoController(IAgendamentoService service)
    {
        _service = service;
    }

    private int ProfissionalLogadoId()
    {
        return int.Parse(User.FindFirst("id")!.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(AgendamentoSaida), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AgendamentoSaida>> Criar(AgendamentoEntrada entrada)
    {
        var agendamento = await _service.CriarAsync(ProfissionalLogadoId(), entrada);
        return StatusCode(StatusCodes.Status201Created, agendamento);
    }

    [HttpGet("/api/faturamento")]
    [ProducesResponseType(typeof(FaturamentoSaida), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<FaturamentoSaida>> ObterFaturamento([FromQuery] int ano, [FromQuery] int mes)
    {
        var faturamento = await _service.ObterFaturamentoAsync(ProfissionalLogadoId(), ano, mes);
        return Ok(faturamento);
    }
    
    [HttpPatch("{id}/status")]
    [ProducesResponseType(typeof(AgendamentoSaida), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AgendamentoSaida>> AtualizarStatus(int id, AgendamentoStatusEntrada entrada)
     {
         var agendamento = await _service.AtualizarStatusAsync(id, ProfissionalLogadoId(), entrada.Status);

         if (agendamento == null)
             return NotFound();

         return Ok(agendamento);
     }
    [HttpGet("/api/agenda")]
    [ProducesResponseType(typeof(List<AgendamentoSaida>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<AgendamentoSaida>>> ListarPorData([FromQuery] DateTime data)
    {
        var agendamentos = await _service.ListarPorDataAsync(ProfissionalLogadoId(), data);
        return Ok(agendamentos);
    }

    // GET /api/horarios-livres?data=2026-12-14&servicoId=1  →  ["09:00", "11:00", ...]
    [HttpGet("/api/horarios-livres")]
    [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<string>>> ListarHorariosLivres([FromQuery] DateTime data, [FromQuery] int servicoId)
    {
        var horarios = await _service.ListarHorariosLivresAsync(ProfissionalLogadoId(), data, servicoId);
        return Ok(horarios);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(AgendamentoSaida), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AgendamentoSaida>> ObterPorId(int id)
    {
        var agendamento = await _service.ObterPorIdAsync(id, ProfissionalLogadoId());
        if (agendamento == null)
            return NotFound();
        return Ok(agendamento);
    }
}