using Confere.Leitura;
using Confere.Modelos;

namespace Confere.Servicos;

/// <summary>
/// Lê cada célula com as regras da coluna dela e junta tudo o que está errado. Nunca para no primeiro erro: a pessoa
/// precisa ver todos de uma vez.
/// </summary>
public sealed class Conferencia(TimeProvider relogio)
{
    /// <summary>Longe do valor do meio por mais de tantas vezes, para cima ou para baixo, vira dúvida. Pega zero a mais.</summary>
    private const int VezesLongeDoMeio = 6;
    private const int ValoresParaTerMeio = 8;
    private const int NomesParaComparar = 500;
    private const decimal MaiorDinheiro = 1_000_000_000;

    /// <summary>Uma célula já lida. O texto arrumado é o que vai para o arquivo corrigido.</summary>
    private sealed record Celula(object? Valor, string Arrumada, string? Erro = null, string? Sugestao = null);

    public Resultado Conferir(ModeloDePlanilha modelo, Tabela tabela) => Rodar(modelo, tabela).Resultado;

    /// <summary>O arquivo corrigido: só as linhas certas, com datas, preços e documentos escritos sempre do mesmo jeito.</summary>
    public byte[] Exportar(ModeloDePlanilha modelo, Tabela tabela)
    {
        var (resultado, certas) = Rodar(modelo, tabela);
        return EscritorDeCsv.Gravar([resultado.Colunas.Select(c => c.Nome), .. certas]);
    }

    /// <summary>O modelo que reconhece mais colunas. Nenhum, se nem metade das obrigatórias aparece.</summary>
    public static ModeloDePlanilha? Sugerir(string[] cabecalho) =>
        TodosOsModelos.Lista
            .Select(m => (Modelo: m, Achadas: ReconhecerColunas(m, cabecalho).OfType<Coluna>().ToList()))
            .Where(x => x.Achadas.Count(c => c.Obrigatoria) * 2 >= x.Modelo.Colunas.Count(c => c.Obrigatoria))
            .OrderByDescending(x => x.Achadas.Count(c => c.Obrigatoria) / (double)x.Modelo.Colunas.Count(c => c.Obrigatoria))
            .ThenByDescending(x => x.Achadas.Count)
            .FirstOrDefault().Modelo;

    private (Resultado Resultado, List<string[]> Certas) Rodar(ModeloDePlanilha modelo, Tabela tabela)
    {
        var colunas = ReconhecerColunas(modelo, tabela.Cabecalho);
        var faltando = modelo.Colunas.Where(c => c.Obrigatoria && !colunas.Contains(c)).Select(c => c.Nome).ToArray();
        var achados = new List<Achado>();
        var hoje = DateOnly.FromDateTime(relogio.GetLocalNow().DateTime);

        var linhas = new List<Linha>();
        var arrumadas = new Dictionary<int, string[]>();
        foreach (var crua in tabela.Linhas)
        {
            if (crua.Celulas.Length > colunas.Length)
                achados.Add(new(crua.Numero, null, Gravidade.Erro,
                    $"A linha tem {crua.Celulas.Length} valores e a planilha tem {colunas.Length} colunas. Pode haver um separador sobrando."));

            var valores = new Dictionary<string, object?>();
            arrumadas[crua.Numero] = [.. colunas.Select((coluna, i) =>
            {
                var texto = crua.Celulas.ElementAtOrDefault(i) ?? "";
                if (coluna is null) return texto;
                var celula = Ler(coluna, texto, hoje);
                if (celula.Erro is not null) achados.Add(new(crua.Numero, i, Gravidade.Erro, celula.Erro, celula.Sugestao));
                else valores[coluna.Id] = celula.Valor;
                return celula.Arrumada;
            })];
            linhas.Add(new(crua.Numero, valores));
        }

        achados.AddRange(Repetidos(colunas, linhas));
        achados.AddRange(modelo.Conflitos(linhas)
            .Select(c => new Achado(c.Linha, Posicao(c.Coluna), Gravidade.Erro, c.Mensagem)));

        var comErro = achados.Select(a => a.Linha).ToHashSet();
        var certas = faltando.Length > 0 ? [] : linhas.Where(l => !comErro.Contains(l.Numero)).ToList();

        // As dúvidas vêm depois: um nome parecido em uma linha errada ainda ajuda a consertar a linha.
        achados.AddRange(NomesParecidos(colunas, linhas));
        achados.AddRange(ValoresLonge(colunas, linhas));

        return (new(
            [.. colunas.Select((c, i) => new ColunaLida(c?.Id, c?.Nome ?? tabela.Cabecalho[i], c?.Tipo))],
            faltando,
            [.. achados.OrderBy(a => a.Linha).ThenBy(a => a.Celula).ThenBy(a => a.Gravidade)],
            certas.Count, linhas.Count - certas.Count,
            certas.Count > 0 ? Relatorios.Montar(modelo, certas) : null),
            [.. certas.Select(l => arrumadas[l.Numero])]);

        int? Posicao(string id) => Array.FindIndex(colunas, c => c?.Id == id) is >= 0 and var i ? i : null;
    }

    /// <summary>Para cada coluna do arquivo, a do modelo que tem aquele nome. Nome certo ganha de apelido, e nenhuma se repete.</summary>
    private static Coluna?[] ReconhecerColunas(ModeloDePlanilha modelo, string[] cabecalho)
    {
        var achadas = new Coluna?[cabecalho.Length];
        var chaves = cabecalho.Select(Textos.Chave).ToArray();
        Procurar(c => [c.Nome, c.Id]);
        Procurar(c => c.Apelidos);
        return achadas;

        void Procurar(Func<Coluna, IEnumerable<string>> nomes)
        {
            foreach (var coluna in modelo.Colunas.Except(achadas.OfType<Coluna>()).ToList())
            {
                var nomesDela = nomes(coluna).Select(Textos.Chave).ToHashSet();
                var i = Array.FindIndex(chaves, nomesDela.Contains);
                while (i >= 0 && achadas[i] is not null) i = Array.FindIndex(chaves, i + 1, nomesDela.Contains);
                if (i >= 0) achadas[i] = coluna;
            }
        }
    }

    private static Celula Ler(Coluna coluna, string texto, DateOnly hoje)
    {
        if (texto.Length == 0) return new(null, "", coluna.Obrigatoria ? "Está vazia." : null);
        switch (coluna.Tipo)
        {
            case Tipo.Data:
                var data = Valores.Data(texto);
                if (!data.Certa) return Errada(data.Erro!, data.Sugestao);
                return coluna.NoPassado && data.Valor > hoje
                    ? Errada("Esta data ainda não chegou.") : new(data.Valor, Valores.Escrever(data.Valor));

            case Tipo.Dinheiro or Tipo.Inteiro:
                var numero = Valores.Numero(texto);
                if (numero.Valor is not { } n) return Errada(numero.Erro!, numero.Sugestao);
                if (coluna.Tipo == Tipo.Dinheiro)
                {
                    if (n <= 0) return Errada("Precisa ser maior que zero.");
                    return n <= MaiorDinheiro ? new(n, Valores.Escrever(n, dinheiro: true)) : Errada("Passa de um bilhão.");
                }
                if (n != decimal.Truncate(n)) return Errada("Precisa ser um número inteiro.");
                if (n < coluna.Minimo) return Errada($"Precisa ser {coluna.Minimo} ou mais.");
                return n <= coluna.Maximo ? new(n, Valores.Escrever(n, dinheiro: false)) : Errada($"Precisa ser {coluna.Maximo} ou menos.");

            case Tipo.Cpf: return DeTexto(Valores.Cpf(texto));
            case Tipo.Cep: return DeTexto(Valores.Cep(texto));
            case Tipo.Telefone: return DeTexto(Valores.Telefone(texto));

            case Tipo.Opcao:
                var chave = Textos.Chave(texto);
                foreach (var (certa, jeitos) in coluna.Opcoes)
                    if (jeitos.Append(certa).Any(j => Textos.Chave(j) == chave)) return new(certa, certa);
                var perto = coluna.Opcoes.Keys.FirstOrDefault(o => Textos.Distancia(Textos.Chave(o), chave) <= 2);
                return Errada($"Escolha entre {string.Join(", ", coluna.Opcoes.Keys)}.", perto);

            default: return new(texto, texto);
        }

        Celula Errada(string erro, string? sugestao = null) => new(null, texto, erro, sugestao);
        Celula DeTexto(Lido<string> lido) => lido.Certa ? new(lido.Valor, lido.Valor!) : Errada(lido.Erro!, lido.Sugestao);
    }

    private static IEnumerable<Achado> Repetidos(Coluna?[] colunas, List<Linha> linhas)
    {
        for (var i = 0; i < colunas.Length; i++)
        {
            if (colunas[i] is not { Unica: true } coluna) continue;
            var primeira = new Dictionary<object, int>();
            foreach (var l in linhas)
                if (l[coluna.Id] is { } valor && !primeira.TryAdd(valor, l.Numero))
                    yield return new(l.Numero, i, Gravidade.Erro, $"Repetido: já está na linha {primeira[valor]}.");
        }
    }

    /// <summary>"Carlos Perera" e "Carlos Pereira" dividiriam o relatório em dois vendedores. Sugere o que aparece mais.</summary>
    private static IEnumerable<Achado> NomesParecidos(Coluna?[] colunas, List<Linha> linhas)
    {
        for (var i = 0; i < colunas.Length; i++)
        {
            if (colunas[i] is not { Agrupa: true, Tipo: Tipo.Texto } coluna) continue;
            var nomes = linhas.Where(l => l.Texto(coluna.Id) is not null).GroupBy(l => l.Texto(coluna.Id)!)
                .Select(g => (Nome: g.Key, Chave: Textos.Chave(g.Key), Linhas: g.ToList()))
                .OrderByDescending(n => n.Linhas.Count).ThenBy(n => n.Linhas[0].Numero).ToList();
            if (nomes.Count > NomesParaComparar) continue; // comparar todos com todos ficaria lento, e tantos nomes não são grupos

            for (var raro = 1; raro < nomes.Count; raro++)
            {
                var certo = nomes.Take(raro).FirstOrDefault(n => n.Chave == nomes[raro].Chave
                    || (Parecidos(n.Chave, nomes[raro].Chave) && PodeSerDigitacao(nomes[raro].Linhas.Count, n.Linhas.Count)));
                if (certo.Nome is null) continue;
                var vezes = certo.Linhas.Count == 1 ? "1 vez" : $"{certo.Linhas.Count} vezes";
                foreach (var l in nomes[raro].Linhas)
                    yield return new(l.Numero, i, Gravidade.Duvida, $"Seria “{certo.Nome}”, que aparece {vezes}?", certo.Nome);
            }
        }
    }

    /// <summary>Erro de digitação é raro. Se os dois nomes aparecem bastante, devem ser duas pessoas de verdade.</summary>
    private static bool PodeSerDigitacao(int vezes, int vezesDoCerto) => vezes <= 2 || vezes * 5 <= vezesDoCerto;

    private static bool Parecidos(string a, string b)
    {
        if (!a.Where(char.IsDigit).SequenceEqual(b.Where(char.IsDigit))) return false; // "Bloco 1" e "Bloco 2" são dois lugares
        var tolera = Math.Min(a.Length, b.Length) switch { >= 9 => 2, >= 5 => 1, _ => 0 };
        return Math.Abs(a.Length - b.Length) <= tolera && Textos.Distancia(a, b) <= tolera;
    }

    private static IEnumerable<Achado> ValoresLonge(Coluna?[] colunas, List<Linha> linhas)
    {
        for (var i = 0; i < colunas.Length; i++)
        {
            if (colunas[i] is not { Tipo: Tipo.Dinheiro } coluna) continue;
            var valores = linhas.Select(l => l.Valor(coluna.Id)).OfType<decimal>().Order().ToList();
            if (valores.Count < ValoresParaTerMeio) continue;
            var meio = valores[valores.Count / 2]; // a mediana: um valor absurdo não puxa ela, como puxaria a média
            foreach (var l in linhas)
                if (l.Valor(coluna.Id) is { } v && (v > meio * VezesLongeDoMeio || v < meio / VezesLongeDoMeio))
                    yield return new(l.Numero, i, Gravidade.Duvida,
                        $"Está bem longe dos outros, que ficam perto de {Valores.ParaLer(meio)}. Tem um zero errado?");
        }
    }
}
