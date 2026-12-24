using System.Text;

namespace Confere.Leitura;

/// <summary>
/// Lê CSV do jeito que ele é de verdade: célula entre aspas pode ter o separador, aspas dobradas e até quebra de linha.
/// Um linha.Split(';') erra nos três casos.
/// </summary>
public static class LeitorDeCsv
{
    public const int MaximoDeLinhas = 5_000;
    public const int MaximoDeColunas = 40;

    private static readonly char[] Separadores = [';', ',', '\t', '|'];

    public static Tabela Ler(string texto)
    {
        if (texto.Contains('\0')) throw new ArquivoException("Isto não parece uma planilha em CSV.");

        var (separador, inicio) = AcharSeparador(texto);
        var linhas = Separar(texto, separador, inicio).Where(l => l.Celulas.Any(c => c.Length > 0)).ToList();
        if (linhas.Count == 0) throw new ArquivoException("O arquivo está vazio.");

        var cabecalho = SemVaziasNoFim(linhas[0].Celulas);
        if (cabecalho.Length > MaximoDeColunas)
            throw new ArquivoException($"A planilha tem {cabecalho.Length} colunas. O máximo é {MaximoDeColunas}.");
        if (linhas.Count == 1) throw new ArquivoException("A planilha só tem o cabeçalho, sem nenhuma linha embaixo.");
        if (linhas.Count - 1 > MaximoDeLinhas)
            throw new ArquivoException($"A planilha tem {linhas.Count - 1:N0} linhas. O máximo é {MaximoDeLinhas:N0}.");

        return new(cabecalho, [.. linhas.Skip(1).Select(l => l with { Celulas = NaLargura(l.Celulas, cabecalho.Length) })]);
    }

    /// <summary>O separador é o que mais aparece na primeira linha, sem contar o que está entre aspas.</summary>
    private static (char Separador, int Inicio) AcharSeparador(string texto)
    {
        // O Excel aceita uma primeira linha "sep=;" que só diz qual é o separador.
        if (texto.Length > 4 && texto.StartsWith("sep=", StringComparison.OrdinalIgnoreCase) && texto[5..].IndexOf('\n') is 0 or 1)
            return (texto[4], 5);

        var vezes = new int[Separadores.Length];
        var entreAspas = false;
        var temTexto = false;
        foreach (var c in texto)
        {
            if (c == '"') entreAspas = !entreAspas;
            else if (c is '\n' or '\r' && !entreAspas) { if (temTexto) break; }
            else
            {
                temTexto = true;
                if (!entreAspas && Array.IndexOf(Separadores, c) is >= 0 and var i) vezes[i]++;
            }
        }
        return (Separadores[Array.IndexOf(vezes, vezes.Max())], 0);
    }

    private static List<LinhaDoArquivo> Separar(string texto, char separador, int inicio)
    {
        var linhas = new List<LinhaDoArquivo>();
        var celulas = new List<string>();
        var celula = new StringBuilder();
        var entreAspas = false;
        int linhaAtual = 1, linhaDoRegistro = 1, linhaDasAspas = 0;

        for (var i = inicio; i < texto.Length; i++)
        {
            var c = texto[i];
            if (entreAspas)
            {
                if (c == '\n') linhaAtual++;
                if (c != '"') celula.Append(c);
                else if (i + 1 < texto.Length && texto[i + 1] == '"') { celula.Append('"'); i++; } // "" dentro das aspas vale uma
                else entreAspas = false;
            }
            else if (c == '"' && string.IsNullOrWhiteSpace(celula.ToString()))
            {
                celula.Clear();
                entreAspas = true;
                linhaDasAspas = linhaAtual;
            }
            else if (c == separador) FecharCelula();
            else if (c is '\n' or '\r')
            {
                if (c == '\r' && i + 1 < texto.Length && texto[i + 1] == '\n') i++; // no Windows a linha acaba com dois sinais
                FecharLinha();
            }
            else celula.Append(c);
        }

        if (entreAspas) throw new ArquivoException($"As aspas abertas na linha {linhaDasAspas} nunca fecham.");
        if (celula.Length > 0 || celulas.Count > 0) FecharLinha();
        return linhas;

        void FecharCelula()
        {
            celulas.Add(celula.ToString().Trim());
            celula.Clear();
        }

        void FecharLinha()
        {
            FecharCelula();
            linhas.Add(new(linhaDoRegistro, [.. celulas]));
            celulas.Clear();
            linhaDoRegistro = ++linhaAtual;
        }
    }

    private static string[] SemVaziasNoFim(string[] celulas) => celulas[..(Array.FindLastIndex(celulas, c => c.Length > 0) + 1)];

    /// <summary>Linha curta ganha células vazias. A que sobra continua lá: é sinal de erro, e a conferência avisa.</summary>
    private static string[] NaLargura(string[] celulas, int largura)
    {
        var uteis = SemVaziasNoFim(celulas);
        return uteis.Length >= largura ? uteis : [.. uteis, .. Enumerable.Repeat("", largura - uteis.Length)];
    }
}
