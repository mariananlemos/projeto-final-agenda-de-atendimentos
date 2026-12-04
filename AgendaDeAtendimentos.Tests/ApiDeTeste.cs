using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace AgendaDeAtendimentos.Tests;

// sobe a API de verdade dentro do teste, com um banco SQLite temporário
// (não depende do banco publicado nem do banco local de ninguém)
public class ApiDeTeste : WebApplicationFactory<Program>
{
    private readonly string _arquivoBanco;

    public ApiDeTeste()
    {
        _arquivoBanco = Path.Combine(Path.GetTempPath(), $"agenda-teste-{Guid.NewGuid()}.db");

        // os mesmos nomes de variável que usamos na nuvem
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", $"Data Source={_arquivoBanco}");
        Environment.SetEnvironmentVariable("Jwt__Key", "chave-so-para-os-testes-com-mais-de-32-caracteres");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        // libera o arquivo e apaga o banco temporário
        SqliteConnection.ClearAllPools();
        if (File.Exists(_arquivoBanco))
        {
            File.Delete(_arquivoBanco);
        }
    }
}
