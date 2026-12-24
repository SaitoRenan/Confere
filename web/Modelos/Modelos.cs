using Confere.Leitura;

namespace Confere.Modelos;

/// <summary>Os quatro modelos que o site conhece.</summary>
public static class TodosOsModelos
{
    public static readonly ModeloDePlanilha Vendas = new("vendas", "Vendas de carros",
    [
        new("venda", "Venda", Tipo.Inteiro) { Unica = true, Apelidos = ["Venda Id", "Id", "Número da venda", "Nº"] },
        new("data", "Data", Tipo.Data) { NoPassado = true, Apelidos = ["Data da venda", "DataVenda"] },
        new("marca", "Marca", Tipo.Texto) { Agrupa = true },
        new("modelo", "Modelo", Tipo.Texto) { Apelidos = ["Veículo", "Carro"] },
        new("ano", "Ano", Tipo.Inteiro) { Minimo = 1900, Maximo = 2100, Apelidos = ["Ano do carro"] },
        new("preco", "Preço", Tipo.Dinheiro) { Apelidos = ["Preço da venda", "PrecoVenda", "Valor"] },
        new("vendedor", "Vendedor", Tipo.Texto) { Agrupa = true },
        new("cliente", "Cliente", Tipo.Texto) { Apelidos = ["Comprador"] },
        new("cpf", "CPF", Tipo.Cpf) { Obrigatoria = false, Apelidos = ["CPF do cliente"] },
    ])
    {
        DataDoRelatorio = "data",
        Valor = l => l.Valor("preco") ?? 0,
        Numeros = linhas =>
        [
            new("Vendas", linhas.Count, Tipo.Inteiro),
            new("Faturado", linhas.Sum(l => l.Valor("preco") ?? 0), Tipo.Dinheiro),
            new("Preço médio", linhas.Average(l => l.Valor("preco") ?? 0), Tipo.Dinheiro),
            new("Venda mais cara", linhas.Max(l => l.Valor("preco") ?? 0), Tipo.Dinheiro),
        ],
    };

    public static readonly ModeloDePlanilha Pizzaria = new("pizzaria", "Pedidos da pizzaria",
    [
        new("pedido", "Pedido", Tipo.Inteiro) { Unica = true, Apelidos = ["Número", "Número do pedido", "Nº"] },
        new("data", "Data", Tipo.Data) { NoPassado = true, Apelidos = ["Data do pedido"] },
        new("cliente", "Cliente", Tipo.Texto) { Apelidos = ["Nome"] },
        new("telefone", "Telefone", Tipo.Telefone) { Obrigatoria = false, Apelidos = ["Phone", "Celular"] },
        new("sabor", "Sabor", Tipo.Texto) { Agrupa = true, Apelidos = ["Pizza"] },
        new("tamanho", "Tamanho", Tipo.Opcao)
        {
            Agrupa = true,
            Opcoes = new() { ["Pequena"] = ["P", "Peq"], ["Média"] = ["M", "Med"], ["Grande"] = ["G", "Gde"], ["Família"] = ["F", "GG", "Gigante"] },
        },
        new("quantidade", "Quantidade", Tipo.Inteiro) { Maximo = 100, Apelidos = ["Qtd", "Qtde"] },
        new("preco", "Preço", Tipo.Dinheiro) { Apelidos = ["Preço da pizza", "Valor"] },
    ])
    {
        DataDoRelatorio = "data",
        Valor = ValorDoPedido,
        Numeros = linhas =>
        [
            new("Pedidos", linhas.Count, Tipo.Inteiro),
            new("Faturado", linhas.Sum(ValorDoPedido), Tipo.Dinheiro),
            new("Pizzas", linhas.Sum(l => l.Valor("quantidade") ?? 0), Tipo.Inteiro),
            new("Média por pedido", linhas.Average(ValorDoPedido), Tipo.Dinheiro),
        ],
    };

    public static readonly ModeloDePlanilha Hotel = new("hotel", "Reservas do hotel",
    [
        new("quarto", "Quarto", Tipo.Inteiro) { Agrupa = true, Apelidos = ["Número do quarto"] },
        new("categoria", "Categoria", Tipo.Texto) { Agrupa = true, Apelidos = ["Tipo do quarto"] },
        new("hospede", "Hóspede", Tipo.Texto) { Apelidos = ["Cliente", "Nome"] },
        new("cpf", "CPF", Tipo.Cpf) { Obrigatoria = false },
        new("entrada", "Entrada", Tipo.Data) { Apelidos = ["Data de entrada", "Data início", "Check-in"] },
        new("saida", "Saída", Tipo.Data) { Apelidos = ["Data de saída", "Data fim", "Check-out"] },
        new("diaria", "Diária", Tipo.Dinheiro) { Apelidos = ["Valor da diária", "Valor por dia"] },
    ])
    {
        DataDoRelatorio = "entrada",
        Valor = l => Noites(l) * (l.Valor("diaria") ?? 0),
        Conflitos = ConflitosDoHotel,
        Numeros = linhas =>
        [
            new("Reservas", linhas.Count, Tipo.Inteiro),
            new("Faturado", linhas.Sum(l => Noites(l) * (l.Valor("diaria") ?? 0)), Tipo.Dinheiro),
            new("Noites", linhas.Sum(Noites), Tipo.Inteiro),
            new("Diária média", linhas.Sum(l => Noites(l) * (l.Valor("diaria") ?? 0)) / linhas.Sum(Noites), Tipo.Dinheiro),
        ],
    };

    public static readonly ModeloDePlanilha Alunos = new("alunos", "Cadastro de alunos",
    [
        new("nome", "Nome", Tipo.Texto) { Apelidos = ["Aluno", "Nome do aluno"] },
        new("cpf", "CPF", Tipo.Cpf) { Unica = true, Obrigatoria = false },
        new("nascimento", "Data de nascimento", Tipo.Data) { NoPassado = true, Apelidos = ["DataNascimento", "Nascimento"] },
        new("matricula", "Matrícula", Tipo.Texto) { Unica = true, Apelidos = ["Número da matrícula"] },
        new("operadora", "Operadora", Tipo.Texto) { Obrigatoria = false },
        new("telefone", "Telefone", Tipo.Telefone) { Obrigatoria = false, Apelidos = ["Celular"] },
        new("ddd", "DDD", Tipo.Inteiro) { Obrigatoria = false, Minimo = 11, Maximo = 99 },
        new("logradouro", "Logradouro", Tipo.Texto) { Obrigatoria = false, Apelidos = ["Rua", "Endereço"] },
        new("bairro", "Bairro", Tipo.Texto) { Obrigatoria = false, Agrupa = true },
        new("numero", "Número", Tipo.Texto) { Obrigatoria = false },
        new("cep", "CEP", Tipo.Cep) { Obrigatoria = false },
        new("cidade", "Cidade", Tipo.Texto) { Agrupa = true },
    ])
    {
        Numeros = linhas =>
        [
            new("Alunos", linhas.Count, Tipo.Inteiro),
            new("Cidades", linhas.Select(l => l.Texto("cidade")).Distinct().Count(), Tipo.Inteiro),
            new("Sem telefone", linhas.Count(l => l.Texto("telefone") is null), Tipo.Inteiro),
            new("Sem CPF", linhas.Count(l => l.Texto("cpf") is null), Tipo.Inteiro),
        ],
    };

    public static readonly ModeloDePlanilha[] Lista = [Vendas, Pizzaria, Hotel, Alunos];

    public static ModeloDePlanilha? Achar(string? id) => Lista.FirstOrDefault(m => m.Id == id);

    private static decimal ValorDoPedido(Linha l) => (l.Valor("quantidade") ?? 0) * (l.Valor("preco") ?? 0);

    private static int Noites(Linha l) => l.Data("saida") is { } saida && l.Data("entrada") is { } entrada ? saida.DayNumber - entrada.DayNumber : 0;

    /// <summary>
    /// Duas reservas do mesmo quarto não podem ter uma noite em comum. Em vez de comparar todas com todas, põe as de cada
    /// quarto em ordem de entrada: aí basta comparar cada uma com a que sai mais tarde entre as anteriores.
    /// </summary>
    private static IEnumerable<Conflito> ConflitosDoHotel(IReadOnlyList<Linha> linhas)
    {
        var comDatas = linhas.Where(l => l.Data("entrada") is not null && l.Data("saida") is not null).ToList();
        foreach (var l in comDatas.Where(l => Noites(l) <= 0))
            yield return new(l.Numero, "saida", "A saída precisa ser depois da entrada.");

        foreach (var quarto in comDatas.Where(l => Noites(l) > 0 && l.Valor("quarto") is not null).GroupBy(l => l.Valor("quarto")))
        {
            Linha? ultima = null;
            foreach (var l in quarto.OrderBy(l => l.Data("entrada")).ThenBy(l => l.Numero))
            {
                // Entrar no dia em que o outro sai pode: ele sai de manhã.
                if (ultima is not null && l.Data("entrada") < ultima.Data("saida"))
                    yield return new(l.Numero, "entrada",
                        $"O quarto {quarto.Key:0} já está ocupado até {Valores.Escrever(ultima.Data("saida")!.Value)} (linha {ultima.Numero}).");
                if (ultima is null || l.Data("saida") > ultima.Data("saida")) ultima = l;
            }
        }
    }
}
