using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Exceptions;
using AgendaDeAtendimentos.Models;
using AgendaDeAtendimentos.Repositories;
using AgendaDeAtendimentos.Services;

namespace AgendaDeAtendimentos.Tests;

public class HorariosLivresTests : IDisposable
{
    private const int Segunda = 1; // 23/11/2026 é segunda-feira

    private readonly BancoDeTeste _banco;
    private readonly AgendamentoService _service;
    private readonly ExpedienteService _expedienteService;
    private readonly int _profissionalA;
    private readonly int _profissionalB;
    private readonly Cliente _cliente;
    private readonly Servico _servico60; // serviço de 60 minutos

    public HorariosLivresTests()
    {
        _banco = new BancoDeTeste();
        _profissionalA = _banco.CriarProfissional("ana");
        _profissionalB = _banco.CriarProfissional("bia");

        _expedienteService = new ExpedienteService(new ExpedienteRepository(_banco.Context));
        _service = new AgendamentoService(
            new AgendamentoRepository(_banco.Context),
            new ClienteRepository(_banco.Context),
            new ServicoRepository(_banco.Context),
            _expedienteService);

        _cliente = new Cliente { ProfissionalId = _profissionalA, Nome = "Carla Dias", Telefone = "11988887777" };
        _servico60 = new Servico { ProfissionalId = _profissionalA, Nome = "Manicure", DuracaoMinutos = 60, Preco = 80.00m };
        _banco.Context.Clientes.Add(_cliente);
        _banco.Context.Servicos.Add(_servico60);
        _banco.Context.SaveChanges();
    }

    public void Dispose()
    {
        _banco.Dispose();
    }

    private async Task<AgendamentoSaida> Agendar(int hora)
    {
        return await _service.CriarAsync(_profissionalA, new AgendamentoEntrada
        {
            ClienteId = _cliente.Id,
            ServicoId = _servico60.Id,
            DataHoraInicio = new DateTime(2026, 11, 23, hora, 0, 0)
        });
    }

    [Fact]
    public async Task Exemplo_Do_Enunciado_Mostra_So_09h_E_11h()
    {
        // expediente das 09:00 às 12:00, um agendamento das 10:00 às 11:00 e um serviço de 60 minutos
        await _expedienteService.SalvarAsync(_profissionalA, Segunda, new ExpedienteEntrada { HoraInicio = "09:00", HoraFim = "12:00" });
        await Agendar(10);

        var horarios = await _service.ListarHorariosLivresAsync(_profissionalA, new DateTime(2026, 11, 23), _servico60.Id);

        // 09:30 não aparece porque terminaria às 10:30, dentro do agendamento das 10:00
        Assert.Equal(new List<string> { "09:00", "11:00" }, horarios);
    }

    [Fact]
    public async Task Sem_Agendamentos_Mostra_Todos_De_30_Em_30_Minutos()
    {
        await _expedienteService.SalvarAsync(_profissionalA, Segunda, new ExpedienteEntrada { HoraInicio = "09:00", HoraFim = "11:00" });

        var horarios = await _service.ListarHorariosLivresAsync(_profissionalA, new DateTime(2026, 11, 23), _servico60.Id);

        // o último começa às 10:00, porque às 10:30 o serviço passaria das 11:00
        Assert.Equal(new List<string> { "09:00", "09:30", "10:00" }, horarios);
    }

    [Fact]
    public async Task Dia_Sem_Expediente_Nao_Tem_Horarios()
    {
        await _expedienteService.SalvarAsync(_profissionalA, Segunda, new ExpedienteEntrada { HoraInicio = "09:00", HoraFim = "12:00" });

        // 24/11/2026 é terça-feira, sem expediente
        var horarios = await _service.ListarHorariosLivresAsync(_profissionalA, new DateTime(2026, 11, 24), _servico60.Id);

        Assert.Empty(horarios);
    }

    [Fact]
    public async Task Agendamento_Cancelado_Libera_O_Horario()
    {
        await _expedienteService.SalvarAsync(_profissionalA, Segunda, new ExpedienteEntrada { HoraInicio = "09:00", HoraFim = "12:00" });
        var agendamento = await Agendar(10);
        await _service.AtualizarStatusAsync(agendamento.Id, _profissionalA, StatusAgendamento.Cancelado);

        var horarios = await _service.ListarHorariosLivresAsync(_profissionalA, new DateTime(2026, 11, 23), _servico60.Id);

        Assert.Contains("10:00", horarios);
    }

    [Fact]
    public async Task Servico_De_Outra_Profissional_Da_Erro_No_Campo_ServicoId()
    {
        var erro = await Assert.ThrowsAsync<ValidacaoException>(() =>
            _service.ListarHorariosLivresAsync(_profissionalB, new DateTime(2026, 11, 23), _servico60.Id));

        Assert.Equal("servicoId", erro.Campo);
    }
}
