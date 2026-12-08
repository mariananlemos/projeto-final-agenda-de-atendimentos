using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Models;

namespace AgendaDeAtendimentos.Services;

public interface IAgendamentoService
{
    Task<AgendamentoSaida> CriarAsync(int profissionalId, AgendamentoEntrada entrada);
    Task<FaturamentoSaida> ObterFaturamentoAsync(int profissionalId, int ano, int mes);
    Task<List<AgendamentoSaida>> ListarPorDataAsync(int profissionalId, DateTime data);
    Task<AgendamentoSaida?> ObterPorIdAsync(int id, int profissionalId);
    Task<AgendamentoSaida?> AtualizarStatusAsync(int id, int profissionalId, StatusAgendamento novoStatus);
    Task<List<string>> ListarHorariosLivresAsync(int profissionalId, DateTime data, int servicoId);
}