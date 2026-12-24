using Confere.Leitura;
using Confere.Modelos;
using Confere.Servicos;

namespace Confere.Testes;

public class ConferenciaTestes
{
    private sealed class DiaParado(DateTime dia) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(dia, TimeSpan.Zero);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static readonly Conferencia Servico = new(new DiaParado(new(2026, 12, 24, 12, 0, 0)));

    private const string CabecalhoVendas = "Venda;Data;Marca;Modelo;Ano;Preço;Vendedor;Cliente;CPF\n";

    private static Resultado Conferir(ModeloDePlanilha modelo, string csv) => Servico.Conferir(modelo, LeitorDeCsv.Ler(csv));
    private static string Vendas(params string[] linhas) => CabecalhoVendas + string.Join('\n', linhas);
    private static string Venda(int id, string preco = "50.000,00", string vendedor = "Ana Souza", string data = "10/01/2026") =>
        $"{id};{data};Fiat;Mobi;2023;{preco};{vendedor};João;";

    [Fact]
    public void Mostra_todos_os_erros_de_uma_vez_com_linha_e_coluna()
    {
        var r = Conferir(TodosOsModelos.Vendas, Vendas("x;30/02/2026;Fiat;Mobi;2023;;Ana;João;123", Venda(2)));

        Assert.Equal([(2, 0), (2, 1), (2, 5), (2, 8)], r.Achados.Select(a => (a.Linha, a.Celula!.Value)));
        Assert.Equal((1, 1), (r.LinhasCertas, r.LinhasComErro));
    }

    [Fact]
    public void Linha_com_erro_fica_fora_do_relatorio()
    {
        var r = Conferir(TodosOsModelos.Vendas, Vendas(Venda(1, "10.000"), Venda(2, "20.000"), Venda(3, "abc")));

        Assert.Equal(30_000, r.Relatorio!.Numeros.Single(n => n.Nome == "Faturado").Valor);
        Assert.Equal(15_000, r.Relatorio.Numeros.Single(n => n.Nome == "Preço médio").Valor);
    }

    [Fact]
    public void Reconhece_a_coluna_por_apelido_e_em_qualquer_ordem_e_deixa_passar_a_desconhecida()
    {
        var r = Conferir(TodosOsModelos.Vendas, "OBS;comprador;PRECO DA VENDA;Data_da_Venda;id;Marca;Carro;Ano;Vendedor\nok;João;1;10/01/2026;1;Fiat;Mobi;2023;Ana");

        Assert.Equal([null, "cliente", "preco", "data", "venda", "marca", "modelo", "ano", "vendedor"], r.Colunas.Select(c => c.Id));
        Assert.Equal((1, 0), (r.LinhasCertas, r.Achados.Length));
    }

    [Fact]
    public void Sem_uma_coluna_obrigatoria_nao_ha_relatorio()
    {
        var r = Conferir(TodosOsModelos.Vendas, "Venda;Data\n1;10/01/2026");

        Assert.Contains("Preço", r.Faltando);
        Assert.DoesNotContain("CPF", r.Faltando);
        Assert.Null(r.Relatorio);
    }

    [Fact]
    public void Numero_de_venda_repetido_aponta_a_primeira()
    {
        var r = Conferir(TodosOsModelos.Vendas, Vendas(Venda(7), Venda(8), Venda(7)));
        Assert.Equal((4, "Repetido: já está na linha 2."), (r.Achados.Single().Linha, r.Achados.Single().Mensagem));
    }

    [Fact]
    public void Venda_com_data_que_ainda_nao_chegou_e_erro_e_a_de_hoje_nao()
    {
        var r = Conferir(TodosOsModelos.Vendas, Vendas(Venda(1, data: "24/12/2026"), Venda(2, data: "25/12/2026")));
        Assert.Equal(3, r.Achados.Single().Linha);
    }

    [Fact]
    public void Nome_quase_igual_vira_duvida_com_o_que_aparece_mais()
    {
        var r = Conferir(TodosOsModelos.Vendas, Vendas(
            Venda(1, vendedor: "Carlos Perera"), Venda(2, vendedor: "Carlos Pereira"), Venda(3, vendedor: "Carlos Pereira"), Venda(4, vendedor: "CARLOS PEREIRA")));

        Assert.Equal([(2, "Carlos Pereira"), (5, "Carlos Pereira")], r.Achados.Select(a => (a.Linha, a.Sugestao)));
        Assert.All(r.Achados, a => Assert.Equal(Gravidade.Duvida, a.Gravidade));
        Assert.Equal(4, r.LinhasCertas); // dúvida não tira a linha
    }

    [Theory]
    [InlineData("Bloco 1", "Bloco 2")]
    [InlineData("Ana", "Eva")]
    [InlineData("Fernanda Lima", "Fernando Luz")]
    public void Nomes_diferentes_de_verdade_nao_viram_duvida(string a, string b) =>
        Assert.Empty(Conferir(TodosOsModelos.Vendas, Vendas(Venda(1, vendedor: a), Venda(2, vendedor: b))).Achados);

    [Fact]
    public void Dois_nomes_parecidos_que_aparecem_bastante_sao_duas_pessoas()
    {
        string[] linhas = [.. Enumerable.Range(1, 12).Select(i => Venda(i, vendedor: i % 2 == 0 ? "Mariana Lopes" : "Mariano Lopes"))];
        Assert.Empty(Conferir(TodosOsModelos.Vendas, Vendas(linhas)).Achados);
    }

    [Fact]
    public void Preco_com_zero_a_mais_vira_duvida()
    {
        var linhas = Enumerable.Range(1, 9).Select(i => Venda(i, $"{50 + i}.000,00")).Append(Venda(10, "550.000,00")).ToArray();
        var duvida = Conferir(TodosOsModelos.Vendas, Vendas(linhas)).Achados.Single();
        Assert.Equal((11, Gravidade.Duvida), (duvida.Linha, duvida.Gravidade));
    }

    [Fact]
    public void Linha_com_valor_sobrando_e_erro_da_linha_inteira()
    {
        var achado = Conferir(TodosOsModelos.Vendas, Vendas(Venda(1) + ";mais")).Achados.Single();
        Assert.Null(achado.Celula);
        Assert.Contains("10 valores", achado.Mensagem);
    }

    [Theory]
    [InlineData("P", "Pequena")]
    [InlineData("media", "Média")]
    [InlineData("GG", "Família")]
    public void Tamanho_da_pizza_aceita_o_jeito_que_a_pessoa_escreve(string escrito, string certo)
    {
        var tabela = LeitorDeCsv.Ler($"Pedido;Data;Cliente;Sabor;Tamanho;Quantidade;Preço\n1;10/01/2026;João;Calabresa;{escrito};2;50");
        var saida = LeitorDeCsv.Ler(Codificacao.ParaTexto(Servico.Exportar(TodosOsModelos.Pizzaria, tabela)));

        Assert.Equal(certo, saida.Linhas.Single().Celulas[4]);
        Assert.Equal(100, Servico.Conferir(TodosOsModelos.Pizzaria, tabela).Relatorio!.Numeros.Single(n => n.Nome == "Faturado").Valor);
    }

    private static Resultado Hotel(params string[] linhas) =>
        Conferir(TodosOsModelos.Hotel, "Quarto;Categoria;Hóspede;Entrada;Saída;Diária\n" + string.Join('\n', linhas));

    [Fact]
    public void Quarto_nao_pode_ter_duas_pessoas_na_mesma_noite()
    {
        var r = Hotel(
            "101;Casal;Ana;10/07/2026;20/07/2026;100",
            "101;Casal;Bia;11/07/2026;12/07/2026;100",   // dentro da primeira
            "101;Casal;Caio;19/07/2026;21/07/2026;100",  // ainda bate com a primeira, e não com a do meio
            "101;Casal;Davi;21/07/2026;22/07/2026;100",  // entra no dia em que o outro sai: pode
            "102;Casal;Eva;10/07/2026;20/07/2026;100");  // outro quarto

        Assert.Equal([3, 4], r.Achados.Select(a => a.Linha));
        Assert.All(r.Achados, a => Assert.Contains("(linha 2)", a.Mensagem));
    }

    /// <summary>A conta rápida por ordem de entrada tem de achar conflito nos mesmos quartos que a comparação de todas com todas.</summary>
    [Fact]
    public void Conflito_de_quarto_bate_com_a_conta_mais_simples()
    {
        var sorte = new Random(7);
        for (var vez = 0; vez < 300; vez++)
        {
            var reservas = Enumerable.Range(0, sorte.Next(2, 9))
                .Select(_ => (Quarto: sorte.Next(1, 3), Entrada: sorte.Next(0, 20), Noites: sorte.Next(1, 7))).ToArray();
            var inicio = new DateOnly(2026, 7, 1);
            var r = Hotel([.. reservas.Select(x =>
                $"{x.Quarto};Casal;Ana;{inicio.AddDays(x.Entrada):dd/MM/yyyy};{inicio.AddDays(x.Entrada + x.Noites):dd/MM/yyyy};100")]);

            // Cada reserva bate com alguma que entrou antes (ou no mesmo dia, mais acima na planilha)?
            var esperadas = reservas.Select((x, i) => (x, i)).Where(b => reservas.Select((y, j) => (y, j)).Any(a =>
                    (a.y.Entrada, a.j).CompareTo((b.x.Entrada, b.i)) < 0 && a.y.Quarto == b.x.Quarto && b.x.Entrada < a.y.Entrada + a.y.Noites))
                .Select(b => b.i + 2);
            Assert.Equal(esperadas, r.Achados.Select(a => a.Linha));
        }
    }

    [Fact]
    public void Diaria_vezes_noites_da_o_faturado()
    {
        var r = Hotel("101;Casal;Ana;10/07/2026;13/07/2026;150", "102;Casal;Bia;10/07/2026;11/07/2026;50", "103;Casal;Caio;10/07/2026;10/07/2026;50");

        Assert.Equal([2, 500, 4, 125], r.Relatorio!.Numeros.Select(n => n.Valor));
        Assert.Equal(4, r.Achados.Single().Linha); // entrou e saiu no mesmo dia
    }

    [Fact]
    public void Mes_sem_venda_aparece_com_zero() =>
        Assert.Equal([("2026-01", 1), ("2026-02", 0), ("2026-03", 1)],
            Conferir(TodosOsModelos.Vendas, Vendas(Venda(1), Venda(2, data: "05/03/2026"))).Relatorio!.Meses.Select(m => (m.Nome, m.Linhas)));

    [Fact]
    public void Grupo_com_muitos_nomes_junta_o_resto()
    {
        string[] nomes = ["Alice", "Bernardo", "Cecilia", "Danilo", "Estela", "Fabricio", "Gustavo"];
        var r = Conferir(TodosOsModelos.Vendas, Vendas([.. nomes.Select((n, i) => Venda(i + 1, $"{90 - i}.000", n))]));

        var fatias = r.Relatorio!.Grupos.Single(g => g.Nome == "Vendedor").Fatias;
        Assert.Equal(["Alice", "Bernardo", "Cecilia", "Danilo", "Estela", "Outros 2"], fatias.Select(f => f.Nome));
        Assert.Equal(r.Relatorio.Numeros.Single(n => n.Nome == "Faturado").Valor, fatias.Sum(f => f.Valor));
    }

    [Fact]
    public void Arquivo_corrigido_so_leva_as_linhas_certas_e_passa_na_conferencia()
    {
        var tabela = LeitorDeCsv.Ler(Vendas("1;5/1/2026;Fiat;Mobi;2023;R$ 1.234,5;Ana;=cmd;52998224725", Venda(2, "abc")));
        var saida = LeitorDeCsv.Ler(Codificacao.ParaTexto(Servico.Exportar(TodosOsModelos.Vendas, tabela)));

        Assert.Equal(["1", "05/01/2026", "Fiat", "Mobi", "2023", "1234,50", "Ana", "'=cmd", "529.982.247-25"], saida.Linhas.Single().Celulas);
        Assert.Empty(Servico.Conferir(TodosOsModelos.Vendas, saida).Achados);
    }

    [Fact]
    public void Planilha_no_limite_e_conferida_em_poucos_segundos()
    {
        var linhas = Enumerable.Range(1, LeitorDeCsv.MaximoDeLinhas).Select(i => Venda(i, vendedor: $"Pessoa {(char)('a' + i % 26)}{(char)('a' + i / 26 % 26)}xyzw")).ToArray();
        var tabela = LeitorDeCsv.Ler(Vendas(linhas));
        var relogio = System.Diagnostics.Stopwatch.StartNew();
        Servico.Conferir(TodosOsModelos.Vendas, tabela);
        Assert.True(relogio.Elapsed < TimeSpan.FromSeconds(5), $"levou {relogio.Elapsed}");
    }
}
