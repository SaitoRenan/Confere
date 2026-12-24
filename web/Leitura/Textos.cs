using System.Globalization;
using System.Text;

namespace Confere.Leitura;

/// <summary>Compara textos que uma pessoa acharia iguais.</summary>
public static class Textos
{
    private const int MaximoDeLetras = 60;

    /// <summary>"Data da Venda", "data_venda" e "DATA DA VENDA" precisam bater: sem acento, sem sinal, em minúscula.</summary>
    public static string Chave(string texto)
    {
        var chave = new StringBuilder();
        foreach (var c in texto.Normalize(NormalizationForm.FormD)) // separa o "ã" em "a" e "~"
            if (char.IsLetterOrDigit(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                chave.Append(char.ToLowerInvariant(c));
        return chave.ToString();
    }

    /// <summary>
    /// Quantas letras é preciso trocar, pôr ou tirar para um texto virar o outro (distância de Levenshtein).
    /// "Perera" e "Pereira" têm distância 1. A conta cresce com o tamanho dos dois, então texto muito longo nem é comparado:
    /// sem esse limite, duas células enormes travariam o servidor.
    /// </summary>
    public static int Distancia(string a, string b)
    {
        if (Math.Max(a.Length, b.Length) > MaximoDeLetras) return int.MaxValue;
        var anterior = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var atual = new int[b.Length + 1];
            atual[0] = i;
            for (var j = 1; j <= b.Length; j++)
                atual[j] = Math.Min(
                    Math.Min(anterior[j], atual[j - 1]) + 1,            // tirar ou pôr uma letra
                    anterior[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));  // manter ou trocar
            anterior = atual;
        }
        return anterior[^1];
    }
}
