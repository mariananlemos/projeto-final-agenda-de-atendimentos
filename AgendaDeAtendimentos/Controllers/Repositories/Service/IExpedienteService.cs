using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Models;

namespace AgendaDeAtendimentos.Services;

public interface IExpedienteService
{
    Task<List<ExpedienteSaida>> ListarAsync(int profissionalId);
    Task<ExpedienteSaida> SalvarAsync(int profissionalId, int dia, ExpedienteEntrada expedienteEntrada);
    Task<bool> ExcluirAsync(int profissionalId, int dia);

    // vai ser usado na parte de agendamentos: dia sem expediente não permite atendimento
    Task<bool> PodeAtenderAsync(int profissionalId, DateTime inicio, DateTime fim);

    // usado nos horários livres: devolve o expediente do dia da semana da data (ou null se não atende)
    Task<Expediente?> BuscarExpedienteDoDiaAsync(int profissionalId, DateTime data);
}
