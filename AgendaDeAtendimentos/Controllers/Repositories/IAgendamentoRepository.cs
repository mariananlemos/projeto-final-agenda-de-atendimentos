using AgendaDeAtendimentos.Models;

namespace AgendaDeAtendimentos.Repositories;

public interface IAgendamentoRepository
{
    Task<List<Agendamento>> ListarAtivosPorDataAsync(int profissionalId, DateTime data);
    Task CadastrarAsync(Agendamento agendamento);
    Task<List<Agendamento>> ListarPorDataAsync(int profissionalId, DateTime data);
    Task<Agendamento?> ObterPorIdAsync(int id, int profissionalId);
}