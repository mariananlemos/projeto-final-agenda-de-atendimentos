using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Exceptions;
using AgendaDeAtendimentos.Models;
using AgendaDeAtendimentos.Repositories;
using AgendaDeAtendimentos.Services;

namespace AgendaDeAtendimentos.Tests;

public class FaturamentoTests : IDisposable
{
    private const int Segunda = 1; // 23/11/2026 é segunda-feira

    private readonly BancoDeTeste _banco;
    private readonly AgendamentoService _service;
    private readonly ExpedienteService _expedienteService;
    private readonly int _profissionalA;
    private readonly int _profissionalB;
    private readonly Cliente _cliente;
    private readonly Servico _manicure;   // R$ 80
    private readonly Servico _peEMao;     // R$ 120

    public FaturamentoTests()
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
        _manicure = new Servico { ProfissionalId = _profissionalA, Nome = "Manicure", DuracaoMinutos = 60, Preco = 80.00m };
        _peEMao = new Servico { ProfissionalId = _profissionalA, Nome = "Pé e mão", DuracaoMinutos = 60, Preco = 120.00m };
        _banco.Context.Clientes.Add(_cliente);
        _banco.Context.Servicos.AddRange(_manicure, _peEMao);
        _banco.Context.SaveChanges();
    }

    public void Dispose()
    {
        _banco.Dispose();
    }

    private async Task<AgendamentoSaida> Agendar(Servico servico, int hora, StatusAgendamento status)
    {
        var agendamento = await _service.CriarAsync(_profissionalA, new AgendamentoEntrada
        {
            ClienteId = _cliente.Id,
            ServicoId = servico.Id,
            DataHoraInicio = new DateTime(2026, 11, 23, hora, 0, 0)
        });
        await _service.AtualizarStatusAsync(agendamento.Id, _profissionalA, status);
        return agendamento;
    }

    [Fact]
    public async Task Faturamento_Soma_So_Os_Concluidos_Do_Mes()
    {
        await _expedienteService.SalvarAsync(_profissionalA, Segunda, new ExpedienteEntrada { HoraInicio = "08:00", HoraFim = "18:00" });

        // exemplo do enunciado: 80 + 80 + 120 = 280
        await Agendar(_manicure, 9, StatusAgendamento.Concluido);
        await Agendar(_manicure, 10, StatusAgendamento.Concluido);
        await Agendar(_peEMao, 11, StatusAgendamento.Concluido);

        // Faltou e Cancelado não entram na conta
        await Agendar(_peEMao, 13, StatusAgendamento.Faltou);
        await Agendar(_peEMao, 14, StatusAgendamento.Cancelado);

        var faturamento = await _service.ObterFaturamentoAsync(_profissionalA, 2026, 11);

        Assert.Equal(280.00m, faturamento.Total);
        Assert.Equal(3, faturamento.Quantidade);
    }

    [Fact]
    public async Task Faturamento_Usa_O_Preco_Do_Dia_Do_Agendamento()
    {
        await _expedienteService.SalvarAsync(_profissionalA, Segunda, new ExpedienteEntrada { HoraInicio = "08:00", HoraFim = "18:00" });
        await Agendar(_manicure, 9, StatusAgendamento.Concluido);

        // o serviço fica mais caro depois, mas o agendamento continua com R$ 80
        _manicure.Preco = 90.00m;
        await _banco.Context.SaveChangesAsync();

        var faturamento = await _service.ObterFaturamentoAsync(_profissionalA, 2026, 11);

        Assert.Equal(80.00m, faturamento.Total);
    }

    [Fact]
    public async Task Mes_Sem_Atendimentos_Da_Zero()
    {
        var faturamento = await _service.ObterFaturamentoAsync(_profissionalA, 2026, 10);

        Assert.Equal(0m, faturamento.Total);
        Assert.Equal(0, faturamento.Quantidade);
    }

    [Fact]
    public async Task Outra_Profissional_Nao_Ve_O_Faturamento()
    {
        await _expedienteService.SalvarAsync(_profissionalA, Segunda, new ExpedienteEntrada { HoraInicio = "08:00", HoraFim = "18:00" });
        await Agendar(_manicure, 9, StatusAgendamento.Concluido);

        var faturamentoDaBia = await _service.ObterFaturamentoAsync(_profissionalB, 2026, 11);

        Assert.Equal(0m, faturamentoDaBia.Total);
        Assert.Equal(0, faturamentoDaBia.Quantidade);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public async Task Mes_Invalido_Da_Erro_No_Campo_Mes(int mes)
    {
        var erro = await Assert.ThrowsAsync<ValidacaoException>(() =>
            _service.ObterFaturamentoAsync(_profissionalA, 2026, mes));

        Assert.Equal("mes", erro.Campo);
    }
}
