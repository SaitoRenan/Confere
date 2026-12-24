using System.Text;

namespace Confere.Leitura;

/// <summary>Grava o CSV que o Excel em português abre certo: ponto e vírgula, UTF-8 com a marca no começo.</summary>
public static class EscritorDeCsv
{
    public static byte[] Gravar(IEnumerable<IEnumerable<string>> linhas)
    {
        var texto = new StringBuilder();
        foreach (var linha in linhas) texto.AppendJoin(';', linha.Select(Proteger)).Append("\r\n");
        return [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(texto.ToString())];
    }

    private static string Proteger(string celula)
    {
        // Uma célula que começa assim é uma fórmula para o Excel, e fórmula de planilha alheia pode roubar dados.
        // O apóstrofo manda o Excel tratar como texto. Um número negativo não precisa disso.
        if (celula.Length > 0 && "=+-@\t\r".Contains(celula[0]) && !NumeroComSinal(celula)) celula = "'" + celula;
        return celula.AsSpan().ContainsAny(";\"\r\n") ? $"\"{celula.Replace("\"", "\"\"")}\"" : celula;
    }

    private static bool NumeroComSinal(string celula) =>
        celula[0] is '-' or '+' && celula.Length > 1 && !celula.AsSpan(1).ContainsAnyExcept("0123456789.,");
}
