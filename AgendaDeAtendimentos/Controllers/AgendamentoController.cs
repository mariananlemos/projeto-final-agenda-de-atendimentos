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

    /// <summary>
    /// Marca um atendimento para um cliente e um serviço.
    /// A API calcula o horário de fim (início + duração do serviço), copia o preço do serviço
    /// e recusa horário fora do expediente ou em conflito com outro agendamento (400).
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(AgendamentoSaida), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AgendamentoSaida>> Criar(AgendamentoEntrada entrada)
    {
        var agendamento = await _service.CriarAsync(ProfissionalLogadoId(), entrada);
        return StatusCode(StatusCodes.Status201Created, agendamento);
    }

    /// <summary>
    /// Faturamento do mês: soma dos preços e quantidade dos atendimentos Concluídos.
    /// Agendamentos com status Faltou ou Cancelado não entram na conta.
    /// </summary>
    /// <param name="ano">Ano do faturamento, ex.: 2026</param>
    /// <param name="mes">Mês do faturamento, de 1 a 12</param>
    [HttpGet("/api/faturamento")]
    [ProducesResponseType(typeof(FaturamentoSaida), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<FaturamentoSaida>> ObterFaturamento([FromQuery] int ano, [FromQuery] int mes)
    {
        var faturamento = await _service.ObterFaturamentoAsync(ProfissionalLogadoId(), ano, mes);
        return Ok(faturamento);
    }
    
    /// <summary>
    /// Muda o status de um agendamento.
    /// Só sai de Agendado, e só para Concluido, Cancelado ou Faltou. Depois disso não muda mais.
    /// </summary>
    /// <param name="id">Id do agendamento</param>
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
    /// <summary>
    /// Agenda do dia: todos os agendamentos da data, em ordem de horário,
    /// com cliente, serviço, início, fim e status.
    /// </summary>
    /// <param name="data">Data no formato AAAA-MM-DD, ex.: 2026-12-14</param>
    [HttpGet("/api/agenda")]
    [ProducesResponseType(typeof(List<AgendamentoSaida>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<AgendamentoSaida>>> ListarPorData([FromQuery] DateTime data)
    {
        var agendamentos = await _service.ListarPorDataAsync(ProfissionalLogadoId(), data);
        return Ok(agendamentos);
    }

    /// <summary>
    /// Horários de início livres numa data, de 30 em 30 minutos,
    /// onde o serviço inteiro cabe no expediente sem conflitar com outros agendamentos.
    /// </summary>
    /// <param name="data">Data no formato AAAA-MM-DD, ex.: 2026-12-14</param>
    /// <param name="servicoId">Id do serviço</param>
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

    /// <summary>
    /// Consulta um agendamento pelo id.
    /// </summary>
    /// <param name="id">Id do agendamento</param>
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
