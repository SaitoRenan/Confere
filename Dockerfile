# 1) Compila com o SDK completo
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilar
WORKDIR /app
COPY web/*.csproj web/
RUN dotnet restore web
COPY web/ web/
RUN dotnet publish web -c Release -o /pronto

# 2) Roda só com o necessário, sem ser administrador
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=compilar /pronto .
USER app
EXPOSE 8080
# A hospedagem escolhe a porta pela variável PORT. Sem ela, usa a 8080.
CMD ["sh", "-c", "ASPNETCORE_HTTP_PORTS=${PORT:-8080} dotnet Confere.Web.dll"]
