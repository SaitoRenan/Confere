using System.Text;

namespace Confere.Leitura;

/// <summary>Descobre como o texto foi gravado. Errar aqui transforma "João" em "JoÃ£o".</summary>
public static class Codificacao
{
    private static readonly UTF8Encoding Utf8Rigoroso = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    static Codificacao() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static string ParaTexto(byte[] bytes)
    {
        // Todo .xlsx é um arquivo zip por dentro, e todo zip começa com "PK".
        if (bytes.AsSpan().StartsWith("PK"u8))
            throw new ArquivoException("Este é um arquivo do Excel (.xlsx). No Excel, use Salvar como e escolha CSV.");

        if (bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble)) return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        if (bytes.AsSpan().StartsWith(Encoding.Unicode.Preamble)) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);

        // Um acento gravado pelo Excel antigo quase nunca forma um UTF-8 válido. Então: tenta UTF-8, e se der erro é Windows-1252.
        try { return Utf8Rigoroso.GetString(bytes); }
        catch (DecoderFallbackException) { return Encoding.GetEncoding(1252).GetString(bytes); }
    }
}
