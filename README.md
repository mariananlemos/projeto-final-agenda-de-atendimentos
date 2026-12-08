
<div align="center">
  <h1>📅 Agenda de Atendimentos para Profissional Autônoma</h1>
  <h3>Bootcamp de Desenvolvimento Backend com .NET | WoMakersCode</h3>
  <img src="https://capsule-render.vercel.app/api?type=rect&color=C77DFF&height=6&width=800" alt="" />
  <h2><strong>Desafio Final API com .NET — Squad Carmem Portinho</strong></h2>
</div>

## 📖 Sobre o Projeto

Este projeto é a construção de uma **API REST** para gerenciamento de agenda de atendimentos de uma profissional autônoma (manicure, personal trainer, nutricionista, cabeleireira, etc.), desenvolvida como requisito final do Bootcamp de Desenvolvimento Backend com .NET da **WoMakersCode**.

O problema tem três partes: **horários perdidos** (sem visão única, a profissional recusa clientes que poderia atender), **dupla marcação** (dois atendimentos no mesmo horário) e **faturamento invisível** (sem registro do que foi concluído e por quanto). A API resolve isso permitindo que cada profissional:

- crie a própria conta e entre com um token JWT;
- defina o expediente (dias e horários de trabalho);
- cadastre clientes e serviços;
- marque atendimentos, sem permitir horários sobrepostos;
- acompanhe a agenda do dia e atualize o status de cada atendimento;
- consulte o faturamento do mês.

**Público:** salões, consultórios e estúdios de profissionais autônomas.

> A API é o produto final. Não há front-end: quem usa a API é o **Swagger publicado**. A demonstração é feita com a API na nuvem, acessada pelo Swagger público.

🔗 **Swagger publicado:** https://projeto-final-agenda-de-atendimentos.onrender.com/swagger

## 🎯 MVP (Produto Mínimo Viável)

O MVP fecha o fluxo completo, do cadastro ao resultado:

- Cadastro e login da profissional
- Expediente com dias e horários de trabalho
- Cadastro de clientes e serviços
- Agendamento com verificação de conflito de horário
- Mudança de status do agendamento
- Agenda do dia
- Faturamento do mês

**Extra implementado:** horários livres (de 30 em 30 minutos).

**Ficaram para depois:** bloqueio de horário de almoço e cancelamento com antecedência mínima. Sem eles o problema já é resolvido de ponta a ponta, por isso ficaram fora do MVP.

## 🚀 Tecnologias e Dependências

- **Linguagem:** C# (.NET 10)
- **Framework web:** ASP.NET Core Web API
- **ORM:** Entity Framework Core
- **Banco de Dados:** SQLite (arquivo, sem necessidade de servidor)
- **Autenticação:** JWT (Bearer)
- **Documentação:** Swagger / OpenAPI
- **Testes:** xUnit + `WebApplicationFactory` (rodando com `dotnet test`, sem depender do banco publicado)
- **Publicação:** Render, com Docker
- **Versionamento:** Git e GitHub (branches, Conventional Commits, Pull Requests e Kanban no GitHub Projects)

## 🔌 Endpoints

Todas as rotas, exceto cadastro e login, precisam do token no botão **Authorize** do Swagger.

| Método | Rota | O que faz |
|---|---|---|
| POST | `/api/Profissional/Cadastro` | Cadastra a profissional e devolve o token |
| POST | `/api/Profissional/Login-Credenciais` | Login: devolve o token (ou 401) |
| GET | `/api/expediente` | Lista o expediente da semana |
| PUT | `/api/expediente/{dia}` | Cadastra ou altera o expediente do dia (0 = domingo ... 6 = sábado) |
| DELETE | `/api/expediente/{dia}` | Remove o expediente do dia |
| GET · POST | `/api/clientes` | Lista e cadastra clientes |
| GET · PUT · DELETE | `/api/clientes/{id}` | Consulta, altera e exclui cliente (exclusão bloqueada se tiver agendamento) |
| GET · POST | `/api/servicos` | Lista e cadastra serviços |
| GET · PUT · DELETE | `/api/servicos/{id}` | Consulta, altera e exclui serviço (exclusão bloqueada se tiver agendamento) |
| POST | `/api/agendamentos` | Marca um atendimento (calcula o fim, copia o preço, confere expediente e conflito) |
| GET | `/api/agendamentos/{id}` | Consulta um agendamento |
| PATCH | `/api/agendamentos/{id}/status` | Muda o status, ex.: `{ "status": "Concluido" }` |
| GET | `/api/agenda?data=` | Agenda do dia, em ordem de horário |
| GET | `/api/faturamento?ano=&mes=` | Soma e quantidade dos atendimentos concluídos no mês |
| GET | `/api/horarios-livres?data=&servicoId=` | Horários livres de 30 em 30 minutos para um serviço |

## 🗂️ Arquitetura

O código é organizado em camadas, com as regras de negócio no **Service**:

- **Controller:** recebe a requisição, chama o Service e devolve a resposta.
- **Service:** concentra as regras de negócio (conflito, status, faturamento, etc.).
- **Repository:** acesso a dados via EF Core.
- **Data:** `AppDbContext` e configurações de mapeamento.
- **Models / DTOs:** entidades e objetos de entrada/saída.
- **Migrations:** versionamento do banco.

## Modelagem do Banco de Dados (Diagrama ER)

A aplicação utiliza **SQLite** com **Entity Framework Core**, isolando todos os registros por `ProfissionalId` (multi-tenancy por profissional autenticada via JWT).

```mermaid
erDiagram
    PROFISSIONALS ||--o{ CLIENTES : "possui"
    PROFISSIONALS ||--o{ EXPEDIENTES : "define"
    PROFISSIONALS ||--o{ SERVICOS : "oferece"
    PROFISSIONALS ||--o{ AGENDAMENTOS : "realiza"
    CLIENTES ||--o{ AGENDAMENTOS : "participa"
    SERVICOS ||--o{ AGENDAMENTOS : "compõe"

    PROFISSIONALS {
        int Id PK
        string Nome
        string Login
        blob SenhaHash
        blob SenhaSalt
    }

    CLIENTES {
        int Id PK
        int ProfissionalId FK
        string Nome
        string Telefone
    }

    EXPEDIENTES {
        int Id PK
        int ProfissionalId FK
        int DiaSemana
        string HoraInicio
        string HoraFim
    }

    SERVICOS {
        int Id PK
        int ProfissionalId FK
        string Nome
        int DuracaoMinutos
        decimal Preco
    }

    AGENDAMENTOS {
        int Id PK
        int ProfissionalId FK
        int ClienteId FK
        int ServicoId FK
        datetime DataHoraInicio
        datetime DataHoraFim
        decimal PrecoCobrado
        int Status
    }
```

### Regras de Integridade e Histórico

* **Exclusão em Cascata (`Cascade`):** Ao remover uma profissional, seus clientes, expedientes e serviços vinculados são removidos automaticamente.
* **Exclusão Restrita (`Restrict`):** Clientes e serviços que possuem agendamentos vinculados não podem ser excluídos (`409 Conflict`), preservando a integridade do histórico.
* **Congelamento de Preço (`PrecoCobrado`):** O valor do serviço é copiado para o agendamento no momento da criação, garantindo que reajustes futuros na tabela de preços não alterem o histórico financeiro de atendimentos anteriores.
* **Índice Único de Expediente:** Cada profissional pode cadastrar apenas um expediente por dia da semana (`ProfissionalId + DiaSemana`).

## 📋 Regras de Negócio

1. **Conflito de horário:** dois atendimentos não podem se sobrepor (`novo.inicio < existente.fim` e `novo.fim > existente.inicio`). Início exatamente no fim de outro é aceito.
2. **Cancelado libera horário; Faltou continua ocupando.**
3. **Horário de fim calculado na criação** (não muda depois, mesmo que a duração do serviço mude).
4. **Preço copiado para o agendamento** (reajustes não afetam agendamentos antigos).
5. **Faturamento soma só concluídos** (Faltou não entra).
6. **Atendimento precisa caber no expediente** (dia sem expediente não aceita).
7. **Transições de status:** Agendado → Concluído/Cancelado/Faltou. Depois disso, não muda mais.
8. **Horários livres de 30 em 30 minutos** (só aparece se o atendimento inteiro cabe e não conflita).
9. **Datas em ISO 8601** (`2026-11-03T10:00:00`).
10. **Isolamento por profissional:** cada uma vê apenas os próprios dados.
11. **E-mail único e senha mínima de 8 caracteres** (guardada só como hash). O campo `login` precisa ser um e-mail válido.

## 🔐 Autenticação e Segurança

- Senha guardada apenas como hash (HMAC-SHA512 com salt).
- Todas as rotas protegidas por token JWT, exceto cadastro e login. Sem token ou token inválido → **401**.
- Login com dados errados → **401**, sem dizer se o erro foi no login ou na senha.
- Dado inválido → **400**, com a mensagem apontando o campo: `{ "mensagem": "Dados inválidos.", "erros": [{ "campo": "nome", "mensagem": "..." }] }`.
- Segredos (chave JWT, strings de conexão) fora do código, via **user-secrets** ou variáveis de ambiente.
- Botão **Authorize** configurado no Swagger.

## ⚙️ Como executar o projeto localmente

Pré-requisitos: [SDK do .NET 10](https://dotnet.microsoft.com/download) e Git instalados.

### 1. Clonar o repositório

```bash
git clone https://github.com/mariananlemos/projeto-final-agenda-de-atendimentos
cd projeto-final-agenda-de-atendimentos
```

### 2. Configurar os segredos (user-secrets)

A chave do JWT e a string de conexão ficam fora do código:

```bash
cd AgendaDeAtendimentos
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "uma-chave-longa-com-pelo-menos-32-caracteres"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=AgendaApi.db"
```

### 3. Executar a API

```bash
dotnet run
```

O banco SQLite é criado automaticamente pelas migrations quando a API sobe. Acesse o Swagger pelo navegador (verifique a porta no terminal, ex: `http://localhost:5292/swagger`).

### 4. Rodar os testes

Na pasta raiz do repositório:

```bash
dotnet test AgendaDeAtendimentos.Tests
```

Os testes criam o próprio banco (em memória ou num arquivo temporário), então não dependem do banco local nem do publicado.

## ☁️ Publicação

A API está publicada no **Render**, com Docker (`Dockerfile` na raiz do repositório). A cada merge na `main`, o Render publica a nova versão sozinho.

Variáveis de ambiente configuradas no Render (os segredos não ficam no código):

| Variável | Para que serve |
|---|---|
| `Jwt__Key` | Chave que assina o token (mais de 32 caracteres) |
| `ConnectionStrings__DefaultConnection` | Caminho do banco SQLite (`Data Source=/tmp/AgendaApi.db`) |
| `PORT` | Porta da API (`8080`) |

> No plano grátis, a API "dorme" após 15 minutos sem uso (a primeira chamada demora uns 30 segundos) e o banco é recriado quando o servidor reinicia.

## 📸 Demonstração

Pelo [Swagger publicado](https://projeto-final-agenda-de-atendimentos.onrender.com/swagger):

1. `POST /api/Profissional/Cadastro` → `{ "nome": "Ana", "login": "ana@email.com", "senha": "senha12345" }` e copiar o `token`.
2. **Authorize** e colar o token.
3. `PUT /api/expediente/1` → `{ "horaInicio": "08:00", "horaFim": "18:00" }` (segunda-feira).
4. `POST /api/clientes` e `POST /api/servicos`.
5. `POST /api/agendamentos` → `{ "clienteId": 1, "servicoId": 1, "dataHoraInicio": "2026-12-14T10:00:00" }`.
6. `PATCH /api/agendamentos/1/status` → `{ "status": "Concluido" }`.
7. `GET /api/faturamento?ano=2026&mes=12`.

## 👩‍💻 Equipe e Divisão de Responsabilidades

O desenvolvimento foi colaborativo, com cada integrante responsável por uma parte completa do sistema (entidade, migration, repository, service, controller, testes e documentação) e por uma tarefa geral do projeto.

### Aline Shimoi — Base, Autenticação e Segurança ✅

- Estrutura inicial do projeto (.NET 10, pastas, `Program.cs`, banco de dados).
- Entidade `Profissional`.
- `POST /api/Profissional/Cadastro` (e-mail único como login, senha de 8+ caracteres guardada só como hash) e `POST /api/Profissional/Login-Credenciais` (devolve token ou 401).
- Extração da profissional pelo token para isolamento dos dados.
- **Tarefa geral:** segredos fora do código (user-secrets/variáveis de ambiente) e botão **Authorize** no Swagger.
- **Testes:** login que não é e-mail dá 400, e-mail repetido é recusado, login inválido dá 401 e rota sem token dá 401.

### Mariana Nascimento Lemos — Clientes e Expediente ✅

- Entidades `Cliente` e `Expediente`.
- **Clientes:** GET lista, GET por id, POST, PUT, DELETE (bloqueado se tiver agendamento).
- **Expediente:** GET, PUT por dia, DELETE por dia.
- **Tarefa geral:** quadro Kanban no GitHub Projects com as issues e padrão de resposta de erro 400 apontando o campo.
- **Testes:** nome entre 2 e 100 caracteres, exclusão bloqueada, isolamento entre profissionais.

### Luana Ferreira Souza — Serviços e Criação do Agendamento ✅

- Entidades `Servico` e `Agendamento` (tabela que liga cliente e serviço, com dados próprios).
- **Serviços:** GET, GET por id, POST, PUT, DELETE (bloqueado se tiver agendamento).
- `POST /api/agendamentos`: calcula o fim, copia o preço, confere se cabe no expediente e se não há conflito.
- **Tarefa geral:** diagrama das entidades e a parte de modelagem no README.
- **Testes:** conflito (10:30 recusado, 11:00 aceito), cálculo do fim, fora do expediente.

### Marcia Moreira — Agenda, Status, Faturamento e Publicação ✅

- `GET /api/agendamentos/{id}` — consultar agendamento (com isolamento por profissional).
- `GET /api/agenda?data=` — listar atendimentos em ordem de horário.
- `PATCH /api/agendamentos/{id}/status` — atualizar status (só sai de Agendado; depois não muda mais).
- `GET /api/faturamento?ano=&mes=` — soma dos concluídos + quantidade (Faltou não entra).
- **Extra:** `GET /api/horarios-livres?data=&servicoId=` (horários de 30 em 30 min, considerando expediente, duração e conflitos).
- **Tarefa geral:** publicar a API e o banco na nuvem, testar pelo Swagger publicado e montar a base dos testes de endpoint.
- **Testes:** transições de status, faturamento (R$ 280, Faltou não entra), agenda ordenada, isolamento, testes de integração dos endpoints.

## 🔀 Regras de Colaboração e Versionamento (Git Flow)

- Nunca faça commits diretos na branch `main`.
- Para cada tarefa, crie uma branch nova a partir da `main` com prefixos padronizados:
  - `feature/nome-da-tarefa` — funcionalidades novas
  - `fix/nome-do-ajuste` — correções de bugs
  - `docs/nome-do-texto` — atualizações de README
- Commits no padrão **Conventional Commits** (`feat:`, `fix:`, `test:`, `docs:`).
- Ao finalizar, envie para o GitHub (`git push`) e abra um **Pull Request** apontando para a `main`.
- Outra integrante faz o **Code Review** antes do merge.

<div align="center">
  <img src="https://capsule-render.vercel.app/api?type=rect&color=C77DFF&height=6&width=800" alt="" />
</div>
