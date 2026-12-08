using AgendaDeAtendimentos.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using AgendaDeAtendimentos.ProfissionalController;
using AgendaDeAtendimentos.ProfissionalRepository;
using AgendaDeAtendimentos.ProfissionalService;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.OpenApi;
using AgendaDeAtendimentos.Account;
using AgendaDeAtendimentos.AuthenticateService;
using AgendaDeAtendimentos.DTO;
using AgendaDeAtendimentos.Repositories;
using AgendaDeAtendimentos.Services;
using Microsoft.AspNetCore.Mvc;
using AgendaDeAtendimentos.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirAngular", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers()
    // o status do agendamento é aceito e mostrado pelo nome ("Concluido") em vez de número
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
    {
        // padroniza o erro 400 de validação dos DTOs:
        // { "mensagem": "Dados inválidos.", "erros": [ { "campo": "nome", "mensagem": "..." } ] }
        options.InvalidModelStateResponseFactory = context =>
        {
            var resposta = new ErroResposta { Mensagem = "Dados inválidos." };

            foreach(var item in context.ModelState)
            {
                foreach(var erro in item.Value.Errors)
                {
                    // deixa o nome do campo com a primeira letra minúscula, igual ao JSON
                    var campo = item.Key;
                    if(campo.Length > 0)
                    {
                        campo = char.ToLower(campo[0]) + campo.Substring(1);
                    }

                    resposta.Erros.Add(new ErroCampo
                    {
                        Campo = campo,
                        Mensagem = string.IsNullOrEmpty(erro.ErrorMessage) ? "Valor inválido." : erro.ErrorMessage
                    });
                }
            }

            return new BadRequestObjectResult(resposta);
        };
    });
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options =>
    {
        options.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "JWT atuhorization using the bearer scheme."
        });

        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("bearer", document)] = []
        });

        // lê os comentários /// <summary> e /// <example> para mostrar descrições e exemplos no Swagger
        var arquivoXml = Path.Combine(AppContext.BaseDirectory, "AgendaDeAtendimentos.xml");
        if (File.Exists(arquivoXml))
        {
            options.IncludeXmlComments(arquivoXml);
        }
    }
);

// a string de conexão vem dos user-secrets (no computador) ou de variável de ambiente (na nuvem)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

var jwtKey = builder.Configuration["Jwt:Key"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],

            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!)),
            ClockSkew = TimeSpan.Zero
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddScoped<IProfissionalService, ProfissionalService>();
builder.Services.AddScoped<IProfissionalRepository, ProfissionalRepository>();
builder.Services.AddScoped<IAuthenticate, AuthenticateService>();
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IExpedienteRepository, ExpedienteRepository>();
builder.Services.AddScoped<IExpedienteService, ExpedienteService>();
builder.Services.AddScoped<IServicoRepository, ServicoRepository>();
builder.Services.AddScoped<IServicoService, ServicoService>();
builder.Services.AddScoped<IAgendamentoRepository, AgendamentoRepository>();
builder.Services.AddScoped<IAgendamentoService, AgendamentoService>();

var app = builder.Build();

// cria/atualiza o banco com as migrations quando a API sobe (assim funciona na nuvem também)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.UseExceptionHandler(erroApp =>
{
    erroApp.Run(async context =>
    {
        var excecao = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        if (excecao is ValidacaoException validacaoEx)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;

            var resposta = new ErroResposta
            {
                Mensagem = "Dados inválidos.",
                Erros =
                [
                    new ErroCampo
                    {
                        Campo = validacaoEx.Campo,
                        Mensagem = validacaoEx.Message
                    }
                ]
            };

            await context.Response.WriteAsJsonAsync(resposta);
        }
    });
});

// o Swagger fica ligado também na nuvem, porque a demonstração é feita pelo Swagger publicado
app.UseSwagger();
app.UseSwaggerUI();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// deixa a classe Program visível para os testes de endpoint (WebApplicationFactory)
public partial class Program { }
