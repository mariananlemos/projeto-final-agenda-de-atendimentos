using Microsoft.EntityFrameworkCore;
using AgendaDeAtendimentos.Data;
using AgendaDeAtendimentos.Models;

namespace AgendaDeAtendimentos.Repositories;

public class AgendamentoRepository : IAgendamentoRepository
{
    private readonly AppDbContext _context;

    public AgendamentoRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Agendamento>> ListarAtivosPorDataAsync(int profissionalId, DateTime data)
    {
        var inicioDia = data.Date;
        var fimDia = inicioDia.AddDays(1);

        return await _context.Agendamentos
            .Where(a => a.ProfissionalId == profissionalId
                     && a.Status != StatusAgendamento.Cancelado
                     && a.DataHoraInicio >= inicioDia
                     && a.DataHoraInicio < fimDia)
            .ToListAsync();
    }

    public async Task CadastrarAsync(Agendamento agendamento)
    {
        _context.Agendamentos.Add(agendamento);
        await _context.SaveChangesAsync();
    }

    public async Task<(decimal Total, int Quantidade)> ObterFaturamentoAsync(int profissionalId, int ano, int mes)
    {
        var agendamentos = await _context.Agendamentos
            .Where(a => a.ProfissionalId == profissionalId
                    && a.Status == StatusAgendamento.Concluido
                    && a.DataHoraInicio.Year == ano
                    && a.DataHoraInicio.Month == mes)
            .ToListAsync();

        return (agendamentos.Sum(a => a.PrecoCobrado), agendamentos.Count);
    }
    public async Task AtualizarAsync(Agendamento agendamento)
    {
        _context.Agendamentos.Update(agendamento);
        await _context.SaveChangesAsync();
    }

    public async Task<Agendamento?> ObterPorIdAsync(int id, int profissionalId)
    {
        return await _context.Agendamentos
            .Include(a => a.Cliente)
            .Include(a => a.Servico)
            .FirstOrDefaultAsync(a => a.Id == id && a.ProfissionalId == profissionalId);
    }

    public async Task<List<Agendamento>> ListarPorDataAsync(int profissionalId, DateTime data)
    {
        var inicioDia = data.Date;
        var fimDia = inicioDia.AddDays(1);

        return await _context.Agendamentos
            .Include(a => a.Cliente)
            .Include(a => a.Servico)
            .Where(a => a.ProfissionalId == profissionalId
                     && a.DataHoraInicio >= inicioDia
                     && a.DataHoraInicio < fimDia)
            .OrderBy(a => a.DataHoraInicio)
            .ToListAsync();
    }
}