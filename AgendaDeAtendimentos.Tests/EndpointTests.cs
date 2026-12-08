using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AgendaDeAtendimentos.Tests;

// testes dos endpoints: conferem o código HTTP e o formato do JSON
public class EndpointTests : IClassFixture<ApiDeTeste>
{
    private readonly HttpClient _client;

    public EndpointTests(ApiDeTeste api)
    {
        _client = api.CreateClient();
    }

    // cadastra uma profissional nova e devolve o token dela
    private async Task<string> CadastrarEPegarToken()
    {
        var login = "prof" + Guid.NewGuid().ToString("N").Substring(0, 8) + "@teste.com";

        var resposta = await _client.PostAsJsonAsync("/api/Profissional/Cadastro", new
        {
            nome = "Profissional Teste",
            login = login,
            senha = "senha12345"
        });
        resposta.EnsureSuccessStatusCode();

        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("token").GetString()!;
    }

    private async Task<HttpClient> ClienteLogado()
    {
        var token = await CadastrarEPegarToken();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return _client;
    }

    [Fact]
    public async Task Rota_Protegida_Sem_Token_Retorna_401()
    {
        var semToken = new HttpRequestMessage(HttpMethod.Get, "/api/clientes");

        var resposta = await _client.SendAsync(semToken);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Cadastro_Com_Login_Que_Nao_E_Email_Retorna_400()
    {
        var resposta = await _client.PostAsJsonAsync("/api/Profissional/Cadastro", new
        {
            nome = "Profissional Teste",
            login = "semarroba",
            senha = "senha12345"
        });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        var campos = json.GetProperty("erros").EnumerateArray().Select(e => e.GetProperty("campo").GetString());
        Assert.Contains("login", campos);
    }

    [Fact]
    public async Task Cadastro_Com_Email_Repetido_E_Recusado()
    {
        var dados = new
        {
            nome = "Profissional Teste",
            login = "repetida" + Guid.NewGuid().ToString("N").Substring(0, 8) + "@teste.com",
            senha = "senha12345"
        };

        var primeira = await _client.PostAsJsonAsync("/api/Profissional/Cadastro", dados);
        var segunda = await _client.PostAsJsonAsync("/api/Profissional/Cadastro", dados);

        Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, segunda.StatusCode);
    }

    [Fact]
    public async Task Login_Com_Senha_Errada_Retorna_401()
    {
        var resposta = await _client.PostAsJsonAsync("/api/Profissional/Login-Credenciais", new
        {
            login = "ninguem@teste.com",
            senha = "senhaerrada"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task Cadastrar_Cliente_Retorna_201_Com_Os_Dados()
    {
        var client = await ClienteLogado();

        var resposta = await client.PostAsJsonAsync("/api/clientes", new { nome = "Maria Silva", telefone = "(11) 98888-7777" });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(json.GetProperty("id").GetInt32() > 0);
        Assert.Equal("Maria Silva", json.GetProperty("nome").GetString());
        Assert.Equal("(11) 98888-7777", json.GetProperty("telefone").GetString());
    }

    [Fact]
    public async Task Cliente_Com_Nome_Invalido_Retorna_400_Apontando_O_Campo()
    {
        var client = await ClienteLogado();

        var resposta = await client.PostAsJsonAsync("/api/clientes", new { nome = "A", telefone = "11999999999" });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        var campos = json.GetProperty("erros").EnumerateArray().Select(e => e.GetProperty("campo").GetString());
        Assert.Contains("nome", campos);
    }

    [Fact]
    public async Task Faturamento_Retorna_200_Com_Total_E_Quantidade()
    {
        var client = await ClienteLogado();

        var resposta = await client.GetAsync("/api/faturamento?ano=2026&mes=11");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0m, json.GetProperty("total").GetDecimal());
        Assert.Equal(0, json.GetProperty("quantidade").GetInt32());
    }

    [Fact]
    public async Task Faturamento_Com_Mes_Invalido_Retorna_400_E_Nao_500()
    {
        var client = await ClienteLogado();

        var resposta = await client.GetAsync("/api/faturamento?ano=2026&mes=13");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("mes", json.GetProperty("erros")[0].GetProperty("campo").GetString());
    }

    [Fact]
    public async Task Agenda_Do_Dia_Retorna_200_Com_Lista()
    {
        var client = await ClienteLogado();

        var resposta = await client.GetAsync("/api/agenda?data=2026-11-23");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var json = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, json.ValueKind);
    }
}
