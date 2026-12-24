using Confere.Leitura;

namespace Confere.Testes;

public class ValoresTestes
{
    [Theory]
    [InlineData("05/03/2026")]
    [InlineData("5/3/2026")]
    [InlineData("05-03-2026")]
    [InlineData("05.03.2026")]
    [InlineData("2026-03-05")]
    [InlineData("05/03/2026 14:30")]
    [InlineData("2026-03-05T00:00:00")]
    public void Le_a_mesma_data_escrita_de_varios_jeitos(string texto) =>
        Assert.Equal(new DateOnly(2026, 3, 5), Valores.Data(texto).Valor);

    [Theory]
    [InlineData("30/02/2026", "Fevereiro de 2026 não tem dia 30.", null)]
    [InlineData("29/02/2028", null, null)] // 2028 é bissexto
    [InlineData("31/04/2026", "Abril de 2026 não tem dia 31.", null)]
    [InlineData("02/25/2026", "Não existe mês 25.", "25/02/2026")]
    [InlineData("2026-13-04", "Não existe mês 13.", null)]
    [InlineData("45/01/2026", "Não existe dia 45.", null)]
    [InlineData("5/3/26", "O ano precisa de quatro números.", "05/03/2026")]
    [InlineData("15/05/85", "O ano precisa de quatro números.", "15/05/1985")]
    [InlineData("31/02/26", "O ano precisa de quatro números.", null)]
    [InlineData("ontem", "Não é uma data. Escreva como 05/03/2026.", null)]
    public void Explica_a_data_errada_e_sugere_quando_da(string texto, string? erro, string? sugestao)
    {
        var lido = Valores.Data(texto);
        Assert.Equal((erro, sugestao), (lido.Erro, lido.Sugestao));
    }

    [Theory]
    [InlineData("75000", 75000)]
    [InlineData("75.000", 75000)]
    [InlineData("75.000,50", 75000.5)]
    [InlineData("75,000.50", 75000.5)]
    [InlineData("R$ 1.234.567,89", 1234567.89)]
    [InlineData("r$75,5", 75.5)]
    [InlineData("75.5", 75.5)]
    [InlineData("75000.00", 75000)]
    [InlineData("-3", -3)]
    public void Le_numero_do_Brasil_e_de_fora(string texto, double certo) => Assert.Equal((decimal)certo, Valores.Numero(texto).Valor);

    [Theory]
    [InlineData("sob consulta")]
    [InlineData("1.2.3,4,5")]
    [InlineData("R$")]
    [InlineData("1,5E+10")]
    [InlineData("99999999999999999999999999999999999")]
    public void Recusa_o_que_nao_e_numero(string texto) => Assert.NotNull(Valores.Numero(texto).Erro);

    [Fact]
    public void Letra_O_no_lugar_do_zero_ganha_conserto() => Assert.Equal("128.000,00", Valores.Numero("R$ 128.OOO,00").Sugestao);

    [Theory]
    [InlineData("529.982.247-25", "529.982.247-25", null)]
    [InlineData("52998224725", "529.982.247-25", null)]
    [InlineData("1234567890", null, "012.345.678-90")] // o Excel comeu o zero
    [InlineData("529.982.247-52", null, null)]
    [InlineData("111.111.111-11", null, null)]
    [InlineData("123", null, null)]
    [InlineData("1,23457E+10", null, null)]
    public void Confere_o_CPF(string texto, string? valor, string? sugestao)
    {
        var lido = Valores.Cpf(texto);
        Assert.Equal((valor, sugestao, valor is null), (lido.Valor, lido.Sugestao, lido.Erro is not null));
    }

    [Theory]
    [InlineData("69999990101", "(69) 99999-0101")]
    [InlineData("+55 69 99999-0101", "(69) 99999-0101")]
    [InlineData("3421-1234", "3421-1234")]
    [InlineData("99999", null)]
    public void Arruma_o_telefone(string texto, string? certo) => Assert.Equal(certo, Valores.Telefone(texto).Valor);

    [Theory]
    [InlineData("76900000", "76900-000", null)]
    [InlineData("1310100", null, "01310-100")]
    [InlineData("769", null, null)]
    public void Arruma_o_CEP(string texto, string? certo, string? sugestao)
    {
        var lido = Valores.Cep(texto);
        Assert.Equal((certo, sugestao), (lido.Valor, lido.Sugestao));
    }

    [Theory]
    [InlineData("pereira", "perera", 1)]
    [InlineData("casa", "caso", 1)]
    [InlineData("", "abc", 3)]
    [InlineData("igual", "igual", 0)]
    [InlineData("kitten", "sitting", 3)] // o exemplo clássico
    public void Conta_as_letras_diferentes(string a, string b, int distancia)
    {
        Assert.Equal(distancia, Textos.Distancia(a, b));
        Assert.Equal(distancia, Textos.Distancia(b, a));
    }

    [Fact]
    public void Texto_gigante_nao_trava_a_comparacao()
    {
        var relogio = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal(int.MaxValue, Textos.Distancia(new string('a', 1_000_000), new string('b', 1_000_000)));
        Assert.True(relogio.ElapsedMilliseconds < 500);
    }

    [Fact]
    public void Chave_ignora_acento_sinal_e_maiuscula() => Assert.Equal(Textos.Chave("Preço da Venda"), Textos.Chave("PRECO_DA-VENDA"));
}
