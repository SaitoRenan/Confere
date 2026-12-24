using System.Globalization;
using Confere.Leitura;
using Confere.Modelos;

namespace Confere.Servicos;

/// <summary>Soma as linhas certas. São as mesmas consultas LINQ para todos os modelos: o modelo só diz o que somar.</summary>
public static class Relatorios
{
    private const int FatiasPorGrupo = 6;
    private const int MesesNoMaximo = 24;

    public static Relatorio Montar(ModeloDePlanilha modelo, IReadOnlyList<Linha> linhas)
    {
        var valor = modelo.Valor ?? (_ => 1); // sem dinheiro, cada linha vale um
        return new(
            modelo.Valor is not null,
            [.. modelo.Numeros(linhas)],
            modelo.DataDoRelatorio is { } data ? PorMes(linhas, data, valor) : [],
            [.. modelo.Colunas.Where(c => c.Agrupa).Select(c => PorGrupo(linhas, c, valor)).Where(g => g.Fatias.Length > 1)]);
    }

    /// <summary>Um mês sem nada também aparece, com zero. Se ele sumisse, o gráfico esconderia o pior mês.</summary>
    private static Fatia[] PorMes(IReadOnlyList<Linha> linhas, string coluna, Func<Linha, decimal> valor)
    {
        var porMes = linhas.ToLookup(l => PrimeiroDia(l.Data(coluna)!.Value));
        var ultimo = porMes.Max(m => m.Key);
        var primeiro = porMes.Min(m => m.Key);
        if (primeiro < ultimo.AddMonths(1 - MesesNoMaximo)) primeiro = ultimo.AddMonths(1 - MesesNoMaximo);

        var meses = new List<Fatia>();
        for (var mes = primeiro; mes <= ultimo; mes = mes.AddMonths(1))
            meses.Add(new(mes.ToString("yyyy-MM", CultureInfo.InvariantCulture), porMes[mes].Count(), porMes[mes].Sum(valor)));
        return [.. meses];

        static DateOnly PrimeiroDia(DateOnly d) => new(d.Year, d.Month, 1);
    }

    private static Grupo PorGrupo(IReadOnlyList<Linha> linhas, Coluna coluna, Func<Linha, decimal> valor)
    {
        var fatias = linhas
            .GroupBy(l => l[coluna.Id] switch { decimal n => Valores.Escrever(n, dinheiro: false), string t => t, _ => "Sem resposta" })
            .Select(g => new Fatia(g.Key, g.Count(), g.Sum(valor)))
            .OrderByDescending(f => f.Valor).ThenBy(f => f.Nome, StringComparer.Ordinal).ToList();
        if (fatias.Count <= FatiasPorGrupo) return new(coluna.Nome, [.. fatias]);

        var resto = fatias.Skip(FatiasPorGrupo - 1).ToList();
        return new(coluna.Nome,
            [.. fatias.Take(FatiasPorGrupo - 1), new($"Outros {resto.Count}", resto.Sum(f => f.Linhas), resto.Sum(f => f.Valor))]);
    }
}
