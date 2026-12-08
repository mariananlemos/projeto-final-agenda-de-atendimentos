using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Exceptions;
using AgendaDeAtendimentos.Models;
using AgendaDeAtendimentos.Repositories;

namespace AgendaDeAtendimentos.Services;

public class AgendamentoService : IAgendamentoService
{
    private readonly IAgendamentoRepository _agendamentoRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IServicoRepository _servicoRepository;
    private readonly IExpedienteService _expedienteService;

    public AgendamentoService(
        IAgendamentoRepository agendamentoRepository,
        IClienteRepository clienteRepository,
        IServicoRepository servicoRepository,
        IExpedienteService expedienteService)
    {
        _agendamentoRepository = agendamentoRepository;
        _clienteRepository = clienteRepository;
        _servicoRepository = servicoRepository;
        _expedienteService = expedienteService;
    }

    public async Task<AgendamentoSaida> CriarAsync(int profissionalId, AgendamentoEntrada entrada)
    {
        // 1. Verifica se o cliente existe e pertence à profissional logada
        var cliente = await _clienteRepository.BuscarPorIdAsync(profissionalId, entrada.ClienteId);
        if (cliente == null)
        {
            throw new ValidacaoException("clienteId", "Cliente não encontrado.");
        }

        // 2. Verifica se o serviço existe e pertence à profissional logada
        var servico = await _servicoRepository.BuscarPorIdAsync(profissionalId, entrada.ServicoId);
        if (servico == null)
        {
            throw new ValidacaoException("servicoId", "Serviço não encontrado.");
        }

        // 3. Regra 3 e 4: Calcula o horário de fim na criação e congela o preço atual do serviço
        var dataHoraInicio = entrada.DataHoraInicio;
        var dataHoraFim = dataHoraInicio.AddMinutes(servico.DuracaoMinutos);
        var precoCobrado = servico.Preco;

        // 4. Regra 6: Confere se o atendimento cabe no expediente da profissional
        var cabeNoExpediente = await _expedienteService.PodeAtenderAsync(profissionalId, dataHoraInicio, dataHoraFim);
        if (!cabeNoExpediente)
        {
            throw new ValidacaoException("dataHoraInicio", "O horário está fora do expediente ou em um dia sem atendimento.");
        }

        // 5. Regra 1 e 2: Verifica conflito com agendamentos ativos (ignora Cancelados; Faltou continua ocupando)
        var agendamentosDoDia = await _agendamentoRepository.ListarAtivosPorDataAsync(profissionalId, dataHoraInicio.Date);
        bool temConflito = agendamentosDoDia.Any(existente =>
            dataHoraInicio < existente.DataHoraFim && dataHoraFim > existente.DataHoraInicio);

        if (temConflito)
        {
            throw new ValidacaoException("dataHoraInicio", "Já existe um atendimento agendado neste intervalo.");
        }

        // 6. Cria e salva como Agendado
        var agendamento = new Agendamento
        {
            ProfissionalId = profissionalId,
            ClienteId = cliente.Id,
            ServicoId = servico.Id,
            DataHoraInicio = dataHoraInicio,
            DataHoraFim = dataHoraFim,
            PrecoCobrado = precoCobrado,
            Status = StatusAgendamento.Agendado
        };

        await _agendamentoRepository.CadastrarAsync(agendamento);

        return new AgendamentoSaida
        {
            Id = agendamento.Id,
            ClienteId = cliente.Id,
            NomeCliente = cliente.Nome,
            ServicoId = servico.Id,
            NomeServico = servico.Nome,
            DataHoraInicio = agendamento.DataHoraInicio,
            DataHoraFim = agendamento.DataHoraFim,
            PrecoCobrado = agendamento.PrecoCobrado,
            Status = agendamento.Status.ToString()
        };
    }

    public async Task<FaturamentoSaida> ObterFaturamentoAsync(int profissionalId, int ano, int mes)
    {
        if (mes < 1 || mes > 12)
           throw new ValidacaoException("mes", "O mês deve ser um número de 1 a 12.");
           
        var (total, quantidade) = await _agendamentoRepository.ObterFaturamentoAsync(profissionalId, ano, mes);
        return new FaturamentoSaida { Total = total, Quantidade = quantidade };
    }

    // Regra 8: horários livres de 30 em 30 minutos, só onde o serviço inteiro cabe
    // no expediente e não conflita com nenhum agendamento (cancelados não contam)
    public async Task<List<string>> ListarHorariosLivresAsync(int profissionalId, DateTime data, int servicoId)
    {
        var servico = await _servicoRepository.BuscarPorIdAsync(profissionalId, servicoId);
        if (servico == null)
        {
            throw new ValidacaoException("servicoId", "Serviço não encontrado.");
        }

        var horariosLivres = new List<string>();

        var expediente = await _expedienteService.BuscarExpedienteDoDiaAsync(profissionalId, data);
        if (expediente == null)
        {
            return horariosLivres; // dia sem expediente: nenhum horário
        }

        var ocupados = await _agendamentoRepository.ListarAtivosPorDataAsync(profissionalId, data.Date);

        var inicio = data.Date + expediente.HoraInicio.ToTimeSpan();
        var fimDoExpediente = data.Date + expediente.HoraFim.ToTimeSpan();

        // testa cada horário de 30 em 30 minutos enquanto o serviço ainda cabe no expediente
        while (inicio.AddMinutes(servico.DuracaoMinutos) <= fimDoExpediente)
        {
            var fim = inicio.AddMinutes(servico.DuracaoMinutos);

            // mesma regra de conflito do agendamento: novo.inicio < existente.fim e novo.fim > existente.inicio
            bool temConflito = ocupados.Any(a => inicio < a.DataHoraFim && fim > a.DataHoraInicio);
            if (!temConflito)
            {
                horariosLivres.Add(inicio.ToString("HH:mm"));
            }

            inicio = inicio.AddMinutes(30);
        }

        return horariosLivres;
    }

    public async Task<List<AgendamentoSaida>> ListarPorDataAsync(int profissionalId, DateTime data)
    {
        var agendamentos = await _agendamentoRepository.ListarPorDataAsync(profissionalId, data);

        return agendamentos.Select(a => new AgendamentoSaida
        {
            Id = a.Id,
            ClienteId = a.ClienteId,
            NomeCliente = a.Cliente?.Nome ?? string.Empty,
            ServicoId = a.ServicoId,
            NomeServico = a.Servico?.Nome ?? string.Empty,
            DataHoraInicio = a.DataHoraInicio,
            DataHoraFim = a.DataHoraFim,
            PrecoCobrado = a.PrecoCobrado,
            Status = a.Status.ToString()
        }).ToList();
    }

    public async Task<AgendamentoSaida?> ObterPorIdAsync(int id, int profissionalId)
    {
        var agendamento = await _agendamentoRepository.ObterPorIdAsync(id, profissionalId);
        if (agendamento == null)
            return null;

        return new AgendamentoSaida
        {
            Id = agendamento.Id,
            ClienteId = agendamento.ClienteId,
            NomeCliente = agendamento.Cliente?.Nome ?? string.Empty,
            ServicoId = agendamento.ServicoId,
            NomeServico = agendamento.Servico?.Nome ?? string.Empty,
            DataHoraInicio = agendamento.DataHoraInicio,
            DataHoraFim = agendamento.DataHoraFim,
            PrecoCobrado = agendamento.PrecoCobrado,
            Status = agendamento.Status.ToString()
        };
    }

    public async Task<AgendamentoSaida?> AtualizarStatusAsync(int id, int profissionalId, StatusAgendamento novoStatus)
    {
        var agendamento = await _agendamentoRepository.ObterPorIdAsync(id, profissionalId);
        if (agendamento == null)
            return null;

        if (agendamento.Status != StatusAgendamento.Agendado)
            throw new ValidacaoException("status", "Apenas agendamentos com status 'Agendado' podem ser alterados.");

        if (novoStatus != StatusAgendamento.Concluido &&
            novoStatus != StatusAgendamento.Cancelado &&
            novoStatus != StatusAgendamento.Faltou)
        {
            throw new ValidacaoException("status", "Status inválido. Permitidos: Concluido, Cancelado ou Faltou.");
        }

        agendamento.Status = novoStatus;
        await _agendamentoRepository.AtualizarAsync(agendamento);

        return new AgendamentoSaida
        {
            Id = agendamento.Id,
            ClienteId = agendamento.ClienteId,
            NomeCliente = agendamento.Cliente?.Nome ?? string.Empty,
            ServicoId = agendamento.ServicoId,
            NomeServico = agendamento.Servico?.Nome ?? string.Empty,
            DataHoraInicio = agendamento.DataHoraInicio,
            DataHoraFim = agendamento.DataHoraFim,
            PrecoCobrado = agendamento.PrecoCobrado,
            Status = agendamento.Status.ToString()
        };
    }
}