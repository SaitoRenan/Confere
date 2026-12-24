using System.ComponentModel.DataAnnotations;
using Confere.Leitura;
using Confere.Modelos;
using Confere.Servicos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Confere.Controllers;

/// <summary>Os três passos do site: ler o arquivo, conferir a tabela e devolver ela corrigida. Nada fica guardado no servidor.</summary>
[ApiController, Route("api"), EnableRateLimiting("planilhas")]
public sealed class PlanilhasController(Conferencia conferencia) : ControllerBase
{
    public const int TamanhoMaximo = 2 * 1024 * 1024;

    public sealed record ModeloVista(string Id, string Nome, string[] Colunas);
    public sealed record ArquivoLido(Tabela Tabela, string? Modelo);

    /// <summary>A tabela como está na tela, com o que a pessoa já corrigiu.</summary>
    public sealed record Pedido([Required] string? Modelo, [Required] string[]? Cabecalho, [Required] LinhaDoArquivo[]? Linhas);

    [HttpGet("modelos")]
    public IEnumerable<ModeloVista> Modelos() =>
        TodosOsModelos.Lista.Select(m => new ModeloVista(m.Id, m.Nome, [.. m.Colunas.Select(c => c.Nome)]));

    [HttpPost("ler")]
    public async Task<ArquivoLido> Ler(IFormFile arquivo, CancellationToken ct)
    {
        if (arquivo.Length > TamanhoMaximo) throw new ArquivoException("O arquivo passa de 2 MB. Divida em partes menores.");
        using var memoria = new MemoryStream();
        await arquivo.CopyToAsync(memoria, ct);
        var tabela = LeitorDeCsv.Ler(Codificacao.ParaTexto(memoria.ToArray()));
        return new(tabela, Conferencia.Sugerir(tabela.Cabecalho)?.Id);
    }

    [HttpPost("conferir")]
    public Resultado Conferir(Pedido pedido)
    {
        var (modelo, tabela) = Abrir(pedido);
        return conferencia.Conferir(modelo, tabela);
    }

    [HttpPost("exportar")]
    public FileContentResult Exportar(Pedido pedido)
    {
        var (modelo, tabela) = Abrir(pedido);
        return File(conferencia.Exportar(modelo, tabela), "text/csv; charset=utf-8", $"{modelo.Id}-conferida.csv");
    }

    /// <summary>A tabela volta do navegador, então os limites são conferidos de novo: quem chama a API pode mandar qualquer coisa.</summary>
    private static (ModeloDePlanilha, Tabela) Abrir(Pedido pedido)
    {
        var modelo = TodosOsModelos.Achar(pedido.Modelo) ?? throw new ArquivoException("Escolha um modelo de planilha.");
        var (cabecalho, linhas) = (pedido.Cabecalho!, pedido.Linhas!);
        if (cabecalho.Length is 0 or > LeitorDeCsv.MaximoDeColunas || linhas.Length > LeitorDeCsv.MaximoDeLinhas)
            throw new ArquivoException("A planilha é grande demais ou está vazia.");
        if (cabecalho.Contains(null) || linhas.Any(l => l?.Celulas is null || l.Celulas.Contains(null)))
            throw new ArquivoException("A planilha veio incompleta.");
        if (linhas.DistinctBy(l => l.Numero).Count() != linhas.Length)
            throw new ArquivoException("Duas linhas vieram com o mesmo número.");
        return (modelo, new(cabecalho, linhas));
    }
}
