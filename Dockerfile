# Etapa 1: compila e publica a API usando o SDK do .NET 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY AgendaDeAtendimentos/ AgendaDeAtendimentos/
RUN dotnet publish AgendaDeAtendimentos/AgendaDeAtendimentos.csproj -c Release -o /app

# Etapa 2: roda a API só com o runtime (imagem menor)
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# a API escuta na porta 8080 (a mesma configurada no Render)
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "AgendaDeAtendimentos.dll"]
