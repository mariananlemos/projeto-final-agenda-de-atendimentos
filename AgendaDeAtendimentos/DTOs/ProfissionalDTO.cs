using System.ComponentModel.DataAnnotations;

namespace AgendaDeAtendimentos.DTO;

public class ProfissionalCadastro
{
    public int Id {get; set;}
    
    /// <example>Ana Souza</example>
    [Required(ErrorMessage = "O nome é um campo obrigatório.")]
    public string Nome {get; set;}

    /// <example>ana@email.com</example>
    // o login da profissional é o e-mail dela (o enunciado pede e-mail único)
    [Required(ErrorMessage = "O login é um campo obrigatório.")]
    [EmailAddress(ErrorMessage = "O login deve ser um e-mail válido.")]
    public string Login {get; set;}

    /// <example>senha12345</example>
    [Required(ErrorMessage = "A senha é um campo obrigatório")]
    [MinLength(8, ErrorMessage = "A senha precisar ter mais de 8 caracteres")]
    public string Senha {get; set;} = string.Empty;

}
