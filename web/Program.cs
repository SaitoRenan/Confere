using System.Text.Json;
using System.Text.Json.Serialization;
using Confere.Leitura;
using Confere.Servicos;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 8 * 1024 * 1024); // o JSON da tabela é maior que o CSV
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Conferencia>();

// Conferir uma planilha grande usa o processador. Só algumas ao mesmo tempo; as outras esperam na fila.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddConcurrencyLimiter("planilhas", c =>
    {
        c.PermitLimit = Environment.ProcessorCount * 2;
        c.QueueLimit = 100;
        c.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
});

var app = builder.Build();

app.Use((http, proximo) =>
{
    var h = http.Response.Headers;
    h.ContentSecurityPolicy = "default-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    h.XContentTypeOptions = "nosniff";
    h["Referrer-Policy"] = "no-referrer";
    return proximo(http);
});

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // Arquivo ruim é culpa do arquivo, não do servidor: não vai para o log como falha. O resto vai.
    SuppressDiagnosticsCallback = e => e.Exception is ArquivoException,
    ExceptionHandler = ResponderErro,
});

async Task ResponderErro(HttpContext http)
{
    var erro = http.Features.Get<IExceptionHandlerFeature>()?.Error;
    var (status, texto) = erro switch
    {
        ArquivoException a => (400, a.Message),
        BadHttpRequestException { StatusCode: 413 } => (413, "O arquivo passa de 2 MB. Divida em partes menores."),
        _ => (500, "O servidor falhou. Tente de novo."),
    };
    http.Response.StatusCode = status;
    await http.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new()
    {
        HttpContext = http,
        ProblemDetails = new ProblemDetails { Status = status, Detail = texto },
    });
}

app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = r => r.Context.Response.Headers.CacheControl = "no-cache" });
app.UseRateLimiter();
app.MapControllers();
app.MapGet("/saude", () => new { situacao = "ok" });

app.Run();

/// <summary>Deixa os testes ligarem o site inteiro na memória.</summary>
public partial class Program;
