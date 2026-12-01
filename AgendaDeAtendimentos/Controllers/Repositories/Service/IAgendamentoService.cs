using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Models;

namespace AgendaDeAtendimentos.Services;

public interface IAgendamentoService
{
    Task<AgendamentoSaida> CriarAsync(int profissionalId, AgendamentoEntrada entrada);
    Task<AgendamentoSaida?> ObterPorIdAsync(int id, int profissionalId);
    Task<AgendamentoSaida?> AtualizarStatusAsync(int id, int profissionalId, StatusAgendamento novoStatus);
}