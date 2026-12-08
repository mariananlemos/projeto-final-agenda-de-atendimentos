using Microsoft.AspNetCore.Mvc;
using AgendaDeAtendimentos.ProfissionalModels;
using AgendaDeAtendimentos.ProfissionalService;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.AspNetCore.Authorization;
using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Account;

namespace AgendaDeAtendimentos.ProfissionalController;

[ApiController]
[Route("api/[controller]")]

public class ProfissionalController : ControllerBase
{
    private readonly IProfissionalService _service;
    private readonly IAuthenticate _authenticate;
    public ProfissionalController(IProfissionalService service, IAuthenticate authenticate)
    {
        _service = service;
        _authenticate = authenticate;
    }

    /// <summary>
    /// Login: recebe o e-mail (campo login) e a senha e devolve o token.
    /// Dados errados respondem 401, sem dizer se o erro foi no e-mail ou na senha.
    /// </summary>
    [HttpPost("Login-Credenciais")]
    //[Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> BuscarProfissionalPorId(ProfissionalLogin profissionalLogin)
    {
        // login errado devolve 401 (acesso negado), sem dizer se o erro foi no login ou na senha
        var profissional = await _authenticate.BuscarProfissionalPorLogin(profissionalLogin.Login);
        if(profissional == null)
        {
            return Unauthorized(new {message = "Credenciais inválidas."});
        }
        var profissionalValido = await _authenticate.AuthenticateAsync(profissionalLogin.Login, profissionalLogin.Senha);
        if(!profissionalValido)
        {
            return Unauthorized(new {message = "Credenciais inválidas."});
        }

        var token = _authenticate.GenerateToken(profissional.Id, profissional.Login.ToLower());
        return Ok(new {Nome = profissional.Nome, Token = token});
    }

    /// <summary>
    /// Cadastra a profissional e devolve o token.
    /// O login deve ser um e-mail único e a senha precisa ter pelo menos 8 caracteres.
    /// </summary>
    [HttpPost("Cadastro")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CadastrarProfissional(ProfissionalCadastro profissionalCadastro)
    {
        if(!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }
        var profissionalEncontrado = await _service.BuscarProfissionalPorIdAsync(profissionalCadastro.Login);
        if(profissionalEncontrado != null)
        {
            return BadRequest($"Profissional {profissionalCadastro.Login} já cadastrado.");
        }
        try
        {
            var profissionalCadastrado = await _service.CadastrarProfissionalAsync(profissionalCadastro);
            var token = _authenticate.GenerateToken(profissionalCadastrado.Id, profissionalCadastrado.Login.ToLower());
            return Ok(new{Nome = profissionalCadastrado.Nome, Token = token});// CreatedAtAction(nameof(BuscarProfissionalPorId), new {id = profissionalCadastro.Id}, profissionalCadastrado);
        }
        catch(ArgumentException ex)
        {
            return StatusCode(500, new
            {
                Message = ex.Message,
                InnerException = ex.InnerException?.Message
            });
        }
    }
}
