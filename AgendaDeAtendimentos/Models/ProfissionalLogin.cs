using System.ComponentModel.DataAnnotations;

namespace AgendaDeAtendimentos.ProfissionalModels;

public class ProfissionalLogin
{
    /// <example>ana@email.com</example>
    [Required(ErrorMessage = "O login é um campo obrigatório.")]
    public string Login {get; set;}

    /// <example>senha12345</example>
    [Required(ErrorMessage = "A senha é um campo obrigatório")]
    public string Senha {get; set;} = string.Empty;
}
