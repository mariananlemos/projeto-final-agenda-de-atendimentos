using AgendaDeAtendimentos.DTO;

namespace AgendaDeAtendimentos.Services;

public interface IAgendamentoService
{
    Task<AgendamentoSaida> CriarAsync(int profissionalId, AgendamentoEntrada entrada);
    Task<FaturamentoSaida> ObterFaturamentoAsync(int profissionalId, int ano, int mes);
    Task<AgendamentoSaida?> ObterPorIdAsync(int id, int profissionalId);
}