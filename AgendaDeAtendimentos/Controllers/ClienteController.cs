using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Services;

namespace AgendaDeAtendimentos.Controllers;

[ApiController]
[Route("api/clientes")]
[Authorize]
public class ClienteController : ControllerBase
{
    private readonly IClienteService _service;
    public ClienteController(IClienteService service)
    {
        _service = service;
    }

    // pega o id do profissional que está dentro do token JWT
    private int ProfissionalLogadoId()
    {
        return int.Parse(User.FindFirst("id")!.Value);
    }

    /// <summary>
    /// Lista os clientes da profissional logada.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<ClienteSaida>>> Listar()
    {
        var clientes = await _service.ListarAsync(ProfissionalLogadoId());
        return Ok(clientes);
    }

    /// <summary>
    /// Consulta um cliente pelo id.
    /// </summary>
    /// <param name="id">Id do cliente</param>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ClienteSaida>> BuscarPorId(int id)
    {
        var cliente = await _service.BuscarPorIdAsync(ProfissionalLogadoId(), id);
        if(cliente == null)
        {
            return NotFound(new ErroResposta { Mensagem = "Cliente não encontrado." });
        }
        return Ok(cliente);
    }

    /// <summary>
    /// Cadastra um cliente. O nome deve ter de 2 a 100 caracteres e o telefone é salvo como informado.
    /// </summary>
    // não precisa checar o ModelState aqui: o [ApiController] já devolve 400
    // no formato padrão (configurado no Program.cs) quando o DTO é inválido
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ClienteSaida>> Cadastrar(ClienteEntrada clienteEntrada)
    {
        var cliente = await _service.CadastrarAsync(ProfissionalLogadoId(), clienteEntrada);
        return CreatedAtAction(nameof(BuscarPorId), new { id = cliente.Id }, cliente);
    }

    /// <summary>
    /// Altera o nome e o telefone de um cliente.
    /// </summary>
    /// <param name="id">Id do cliente</param>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ClienteSaida>> Atualizar(int id, ClienteEntrada clienteEntrada)
    {
        var cliente = await _service.AtualizarAsync(ProfissionalLogadoId(), id, clienteEntrada);
        if(cliente == null)
        {
            return NotFound(new ErroResposta { Mensagem = "Cliente não encontrado." });
        }
        return Ok(cliente);
    }

    /// <summary>
    /// Exclui um cliente. Cliente com agendamentos não pode ser excluído (409).
    /// </summary>
    /// <param name="id">Id do cliente</param>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Excluir(int id)
    {
        var resultado = await _service.ExcluirAsync(ProfissionalLogadoId(), id);

        if(resultado == ResultadoExclusao.NaoEncontrado)
        {
            return NotFound(new ErroResposta { Mensagem = "Cliente não encontrado." });
        }
        if(resultado == ResultadoExclusao.PossuiAgendamentos)
        {
            return Conflict(new ErroResposta { Mensagem = "Não é possível excluir um cliente que possui agendamentos." });
        }
        return NoContent();
    }
}
