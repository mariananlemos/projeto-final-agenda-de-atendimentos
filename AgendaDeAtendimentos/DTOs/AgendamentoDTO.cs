using System.ComponentModel.DataAnnotations;
using AgendaDeAtendimentos.Models;

namespace AgendaDeAtendimentos.DTO;

public class AgendamentoEntrada
{
    /// <example>1</example>
    [Required(ErrorMessage = "O cliente é obrigatório.")]
    [Range(1, int.MaxValue, ErrorMessage = "Cliente inválido.")]
    public int ClienteId { get; set; }

    /// <example>1</example>
    [Required(ErrorMessage = "O serviço é obrigatório.")]
    [Range(1, int.MaxValue, ErrorMessage = "Serviço inválido.")]
    public int ServicoId { get; set; }

    /// <example>2026-12-14T10:00:00</example>
    [Required(ErrorMessage = "A data e hora de início são obrigatórias.")]
    public DateTime DataHoraInicio { get; set; }
}

public class AgendamentoSaida
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public string NomeCliente { get; set; } = string.Empty;
    public int ServicoId { get; set; }
    public string NomeServico { get; set; } = string.Empty;
    public DateTime DataHoraInicio { get; set; }
    public DateTime DataHoraFim { get; set; }
    public decimal PrecoCobrado { get; set; }
    public string Status { get; set; } = string.Empty;
}
public class FaturamentoSaida
{
    public decimal Total { get; set; }
    public int Quantidade { get; set; }
}
public class AgendamentoStatusEntrada
{
    /// <example>Concluido</example>
    [Required(ErrorMessage = "O status é obrigatório.")]
    public StatusAgendamento Status { get; set; }
}
