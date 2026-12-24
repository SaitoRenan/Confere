using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Confere.Testes;

/// <summary>O site inteiro ligado na memória, com pedidos de verdade.</summary>
public class SiteTestes(WebApplicationFactory<Program> site) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _cliente = site.CreateClient();

    private async Task<HttpResponseMessage> Mandar(byte[] arquivo)
    {
        using var forma = new MultipartFormDataContent { { new ByteArrayContent(arquivo), "arquivo", "planilha.csv" } };
        return await _cliente.PostAsync("/api/ler", forma);
    }

    private static JsonObject Pedido(string? modelo, JsonNode lido) => new()
    {
        ["modelo"] = modelo,
        ["cabecalho"] = lido["tabela"]!["cabecalho"]!.DeepClone(),
        ["linhas"] = lido["tabela"]!["linhas"]!.DeepClone(),
    };

    [Theory]
    [InlineData("vendas", 8, 3)]
    [InlineData("pizzaria", 6, 3)]
    [InlineData("hotel", 5, 2)]
    [InlineData("alunos", 9, 2)]
    public async Task Exemplo_e_reconhecido_conferido_e_corrigido(string modelo, int erros, int duvidas)
    {
        var lido = (await (await Mandar(await _cliente.GetByteArrayAsync($"/exemplos/{modelo}.csv"))).Content.ReadFromJsonAsync<JsonNode>())!;
        Assert.Equal(modelo, (string?)lido["modelo"]);

        var resultado = (await (await _cliente.PostAsJsonAsync("/api/conferir", Pedido(modelo, lido))).Content.ReadFromJsonAsync<JsonNode>())!;
        var gravidades = resultado["achados"]!.AsArray().Select(a => (string)a!["gravidade"]!).ToList();
        Assert.Equal((erros, duvidas), (gravidades.Count(g => g == "erro"), gravidades.Count(g => g == "duvida")));
        Assert.DoesNotContain("\uFFFD", lido.ToJsonString()); // nenhum acento perdido

        var corrigida = await _cliente.PostAsJsonAsync("/api/exportar", Pedido(modelo, lido));
        Assert.Equal("text/csv", corrigida.Content.Headers.ContentType!.MediaType);
        var volta = (await (await Mandar(await corrigida.Content.ReadAsByteArrayAsync())).Content.ReadFromJsonAsync<JsonNode>())!;
        Assert.Equal((int)resultado["linhasCertas"]!, volta["tabela"]!["linhas"]!.AsArray().Count);
    }

    [Fact]
    public async Task Arquivo_ruim_responde_400_com_a_explicacao()
    {
        var resposta = await Mandar(Encoding.UTF8.GetBytes("a;b\n\"1;2"));
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("aspas", (string?)(await resposta.Content.ReadFromJsonAsync<JsonNode>())!["detail"]);
    }

    [Fact]
    public async Task Arquivo_grande_e_recusado() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Mandar(new byte[2 * 1024 * 1024 + 1])).StatusCode);

    [Theory]
    [InlineData("""{"modelo":"nada","cabecalho":["a"],"linhas":[]}""")]
    [InlineData("""{"modelo":"vendas","cabecalho":[],"linhas":[]}""")]
    [InlineData("""{"modelo":"vendas","cabecalho":[null],"linhas":[]}""")]
    [InlineData("""{"modelo":"vendas","cabecalho":["a"],"linhas":[null]}""")]
    [InlineData("""{"modelo":"vendas","cabecalho":["a"],"linhas":[{"numero":1,"celulas":null}]}""")]
    [InlineData("""{"modelo":"vendas","cabecalho":["a"],"linhas":[{"numero":1,"celulas":["x"]},{"numero":1,"celulas":["y"]}]}""")]
    [InlineData("""{"modelo":"vendas"}""")]
    [InlineData("""{""")]
    public async Task Pedido_torto_responde_400_e_nunca_500(string json) =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _cliente.PostAsync("/api/conferir", new StringContent(json, Encoding.UTF8, "application/json"))).StatusCode);

    [Fact]
    public async Task Pagina_abre_com_os_cabecalhos_de_seguranca()
    {
        var resposta = await _cliente.GetAsync("/saude");
        Assert.Contains("default-src 'self'", resposta.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", resposta.Headers.GetValues("X-Content-Type-Options").Single());
    }
}
