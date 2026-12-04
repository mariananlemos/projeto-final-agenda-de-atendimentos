using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Exceptions;
using AgendaDeAtendimentos.Models;
using AgendaDeAtendimentos.Repositories;
using AgendaDeAtendimentos.Services;

namespace AgendaDeAtendimentos.Tests;

public class AgendamentoStatusTests : IDisposable
{
    private const int Segunda = 1; // 23/11/2026 é segunda-feira

    private readonly BancoDeTeste _banco;
    private readonly AgendamentoService _service;
    private readonly ExpedienteService _expedienteService;
    private readonly int _profissionalA;
    private readonly int _profissionalB;
    private readonly Cliente _cliente;
    private readonly Servico _servico;

    public AgendamentoStatusTests()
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
        _servico = new Servico { ProfissionalId = _profissionalA, Nome = "Manicure", DuracaoMinutos = 60, Preco = 80.00m };
        _banco.Context.Clientes.Add(_cliente);
        _banco.Context.Servicos.Add(_servico);
        _banco.Context.SaveChanges();
    }

    public void Dispose()
    {
        _banco.Dispose();
    }

    // cria um agendamento às 9h da segunda 23/11/2026
    private async Task<AgendamentoSaida> CriarAgendamento()
    {
        await _expedienteService.SalvarAsync(_profissionalA, Segunda, new ExpedienteEntrada { HoraInicio = "08:00", HoraFim = "18:00" });

        return await _service.CriarAsync(_profissionalA, new AgendamentoEntrada
        {
            ClienteId = _cliente.Id,
            ServicoId = _servico.Id,
            DataHoraInicio = new DateTime(2026, 11, 23, 9, 0, 0)
        });
    }

    [Theory]
    [InlineData(StatusAgendamento.Concluido)]
    [InlineData(StatusAgendamento.Cancelado)]
    [InlineData(StatusAgendamento.Faltou)]
    public async Task Agendado_Pode_Virar_Concluido_Cancelado_Ou_Faltou(StatusAgendamento novoStatus)
    {
        var agendamento = await CriarAgendamento();

        var atualizado = await _service.AtualizarStatusAsync(agendamento.Id, _profissionalA, novoStatus);

        Assert.NotNull(atualizado);
        Assert.Equal(novoStatus.ToString(), atualizado!.Status);
    }

    [Fact]
    public async Task Depois_De_Concluido_O_Status_Nao_Muda_Mais()
    {
        var agendamento = await CriarAgendamento();
        await _service.AtualizarStatusAsync(agendamento.Id, _profissionalA, StatusAgendamento.Concluido);

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() =>
            _service.AtualizarStatusAsync(agendamento.Id, _profissionalA, StatusAgendamento.Cancelado));

        Assert.Equal("status", erro.Campo);
    }

    [Fact]
    public async Task Nao_Pode_Mudar_De_Agendado_Para_Agendado()
    {
        var agendamento = await CriarAgendamento();

        var erro = await Assert.ThrowsAsync<ValidacaoException>(() =>
            _service.AtualizarStatusAsync(agendamento.Id, _profissionalA, StatusAgendamento.Agendado));

        Assert.Equal("status", erro.Campo);
    }

    [Fact]
    public async Task Outra_Profissional_Nao_Muda_Status_Do_Agendamento()
    {
        var agendamento = await CriarAgendamento();

        var resultado = await _service.AtualizarStatusAsync(agendamento.Id, _profissionalB, StatusAgendamento.Concluido);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task Agenda_Do_Dia_Vem_Em_Ordem_De_Horario()
    {
        await _expedienteService.SalvarAsync(_profissionalA, Segunda, new ExpedienteEntrada { HoraInicio = "08:00", HoraFim = "18:00" });

        // cria primeiro o das 15h e depois o das 9h
        await _service.CriarAsync(_profissionalA, new AgendamentoEntrada { ClienteId = _cliente.Id, ServicoId = _servico.Id, DataHoraInicio = new DateTime(2026, 11, 23, 15, 0, 0) });
        await _service.CriarAsync(_profissionalA, new AgendamentoEntrada { ClienteId = _cliente.Id, ServicoId = _servico.Id, DataHoraInicio = new DateTime(2026, 11, 23, 9, 0, 0) });

        var agenda = await _service.ListarPorDataAsync(_profissionalA, new DateTime(2026, 11, 23));

        Assert.Equal(2, agenda.Count);
        Assert.Equal(9, agenda[0].DataHoraInicio.Hour);
        Assert.Equal(15, agenda[1].DataHoraInicio.Hour);
        Assert.Equal("Carla Dias", agenda[0].NomeCliente);
        Assert.Equal("Manicure", agenda[0].NomeServico);
    }

    [Fact]
    public async Task Agenda_Do_Dia_Nao_Mostra_Agendamentos_De_Outra_Profissional()
    {
        await CriarAgendamento();

        var agendaDaBia = await _service.ListarPorDataAsync(_profissionalB, new DateTime(2026, 11, 23));

        Assert.Empty(agendaDaBia);
    }
}
