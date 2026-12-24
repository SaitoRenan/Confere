using System.Text;
using Confere.Leitura;

namespace Confere.Testes;

public class LeitorTestes
{
    private static string[][] Celulas(string csv) => [.. LeitorDeCsv.Ler(csv).Linhas.Select(l => l.Celulas)];

    [Fact]
    public void Aspas_guardam_separador_aspas_e_quebra_de_linha()
    {
        var t = LeitorDeCsv.Ler("Nome;Nota\r\n\"Silva; Filhos\";\"disse \"\"oi\"\"\"\r\n\"duas\nlinhas\";b\r\nfim;c\r\n");

        Assert.Equal(["Silva; Filhos", "disse \"oi\""], t.Linhas[0].Celulas);
        Assert.Equal(["duas\nlinhas", "b"], t.Linhas[1].Celulas);
        Assert.Equal([2, 3, 5], t.Linhas.Select(l => l.Numero)); // a segunda ocupa as linhas 3 e 4 do arquivo
    }

    [Theory]
    [InlineData("a;b\n1;2")]
    [InlineData("a,b\r\n1,2")]
    [InlineData("a\tb\r1\t2")]
    [InlineData("a|b\n1|2\n")]
    [InlineData("sep=,\r\na,b\r\n1,2")]
    [InlineData("\"a,x,y,z\";b\n1;2")] // as vírgulas de dentro das aspas não contam
    public void Descobre_o_separador_e_o_fim_de_linha(string csv) => Assert.Equal([["1", "2"]], Celulas(csv));

    [Fact]
    public void Pula_linha_em_branco_mas_mantem_o_numero_do_arquivo() =>
        Assert.Equal([3, 6], LeitorDeCsv.Ler("a;b\n\n1;2\n;\n\n3;4").Linhas.Select(l => l.Numero));

    [Fact]
    public void Linha_curta_ganha_vazias_e_a_que_sobra_fica_para_a_conferencia_ver() =>
        Assert.Equal([["1", "", ""], ["1", "2", "3", "4"]], Celulas("a;b;c\n1\n1;2;3;4"));

    [Theory]
    [InlineData("", "vazio")]
    [InlineData("\n\n", "vazio")]
    [InlineData("a;b", "cabeçalho")]
    [InlineData("a;b\n1;\"2\n3;4", "aspas abertas na linha 2")]
    [InlineData("a\0b", "não parece")]
    public void Diz_por_que_nao_deu_para_ler(string csv, string parte) =>
        Assert.Contains(parte, Assert.Throws<ArquivoException>(() => LeitorDeCsv.Ler(csv)).Message);

    [Fact]
    public void Recusa_planilha_grande_demais()
    {
        var linhas = string.Concat(Enumerable.Repeat("1;2\n", LeitorDeCsv.MaximoDeLinhas + 1));
        Assert.Throws<ArquivoException>(() => LeitorDeCsv.Ler("a;b\n" + linhas));
        Assert.Throws<ArquivoException>(() => LeitorDeCsv.Ler(string.Join(';', Enumerable.Repeat("a", 41)) + "\n1"));
    }

    [Fact]
    public void Acento_sai_certo_em_todo_jeito_de_gravar()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        const string texto = "João; Conceição; R$ 5,00 €";
        byte[][] jeitos =
        [
            Encoding.UTF8.GetBytes(texto),
            [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(texto)],
            [.. Encoding.Unicode.Preamble, .. Encoding.Unicode.GetBytes(texto)],
            Encoding.GetEncoding(1252).GetBytes(texto),
        ];
        Assert.All(jeitos, j => Assert.Equal(texto, Codificacao.ParaTexto(j)));
    }

    [Fact]
    public void Arquivo_do_Excel_ganha_uma_explicacao() =>
        Assert.Contains(".xlsx", Assert.Throws<ArquivoException>(() => Codificacao.ParaTexto([.. "PK"u8, 3, 4])).Message);

    /// <summary>Escreve tabelas sorteadas, cheias de sinais difíceis, e confere que a leitura devolve a mesma coisa.</summary>
    [Fact]
    public void O_que_o_escritor_grava_o_leitor_le_igual()
    {
        var sorte = new Random(2026);
        string[] pedacos = ["a", "ç", ";", ",", "\"", "\"\"", "\n", " ", "x y", "1.234,56", "|", "😀"];
        for (var vez = 0; vez < 500; vez++)
        {
            var linhas = Enumerable.Range(0, sorte.Next(2, 6)).Select(_ =>
                Enumerable.Range(0, 3).Select(_ => "z" + string.Concat(sorte.GetItems(pedacos, sorte.Next(5))) + "z").ToArray()).ToArray();

            var t = LeitorDeCsv.Ler(Codificacao.ParaTexto(EscritorDeCsv.Gravar([["um", "dois", "tres"], .. linhas])));

            Assert.Equal(["um", "dois", "tres"], t.Cabecalho);
            Assert.Equal(linhas, t.Linhas.Select(l => l.Celulas));
        }
    }

    [Theory]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("=HYPERLINK(\"http://x\";\"y\")", "\"'=HYPERLINK(\"\"http://x\"\";\"\"y\"\")\"")]
    [InlineData("a=1", "a=1")]
    [InlineData("-12,5", "-12,5")]
    [InlineData("-1+cmd", "'-1+cmd")]
    public void Celula_que_parece_formula_sai_como_texto(string celula, string gravada) =>
        Assert.Equal(gravada + "\r\n", Encoding.UTF8.GetString(EscritorDeCsv.Gravar([[celula]])).TrimStart('\uFEFF'));
}
