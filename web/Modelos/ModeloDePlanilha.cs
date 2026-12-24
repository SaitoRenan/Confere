namespace Confere.Modelos;

public enum Tipo { Texto, Data, Dinheiro, Inteiro, Cpf, Cep, Telefone, Opcao }

/// <summary>Uma coluna que o modelo espera, e as regras dela.</summary>
public sealed record Coluna(string Id, string Nome, Tipo Tipo)
{
    /// <summary>Outros nomes que as pessoas dão para a mesma coluna.</summary>
    public string[] Apelidos { get; init; } = [];
    public bool Obrigatoria { get; init; } = true;
    public bool Unica { get; init; }
    /// <summary>Data que não pode estar no futuro, como a de uma venda.</summary>
    public bool NoPassado { get; init; }
    /// <summary>O relatório soma por esta coluna. Por isso nomes quase iguais nela viram dúvida.</summary>
    public bool Agrupa { get; init; }
    public int Minimo { get; init; } = 1;
    public int Maximo { get; init; } = int.MaxValue;
    /// <summary>Para o tipo Opcao: o valor certo e os jeitos comuns de escrever.</summary>
    public Dictionary<string, string[]> Opcoes { get; init; } = [];
}

/// <summary>Uma linha já lida, com data virando data e número virando número.</summary>
public sealed class Linha(int numero, Dictionary<string, object?> valores)
{
    public int Numero { get; } = numero;
    public DateOnly? Data(string coluna) => valores.GetValueOrDefault(coluna) as DateOnly?;
    public decimal? Valor(string coluna) => valores.GetValueOrDefault(coluna) as decimal?;
    public string? Texto(string coluna) => valores.GetValueOrDefault(coluna) as string;
    public object? this[string coluna] => valores.GetValueOrDefault(coluna);
}

/// <summary>Um problema que só aparece olhando mais de uma célula. A coluna é onde a marca vai ficar na tela.</summary>
public sealed record Conflito(int Linha, string Coluna, string Mensagem);

/// <summary>Um número grande do relatório. A tela escolhe como escrever pelo tipo.</summary>
public sealed record Numero(string Nome, decimal Valor, Tipo Tipo);

/// <summary>Tudo o que muda de uma planilha para outra. Modelo novo é só mais um destes: o resto do código não muda.</summary>
public sealed record ModeloDePlanilha(string Id, string Nome, Coluna[] Colunas)
{
    /// <summary>A coluna de data que separa os meses. Sem ela, o relatório não tem gráfico por mês.</summary>
    public string? DataDoRelatorio { get; init; }
    /// <summary>Quanto a linha vale em dinheiro. Sem isso, o relatório conta linhas.</summary>
    public Func<Linha, decimal>? Valor { get; init; }
    public Func<IReadOnlyList<Linha>, IEnumerable<Numero>> Numeros { get; init; } = _ => [];
    public Func<IReadOnlyList<Linha>, IEnumerable<Conflito>> Conflitos { get; init; } = _ => [];

    public Coluna Coluna(string id) => Colunas.First(c => c.Id == id);
}
