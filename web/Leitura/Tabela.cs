namespace Confere.Leitura;

/// <summary>A planilha como ela veio, só com texto. O número é o da linha no arquivo, o mesmo que o Excel mostra.</summary>
public sealed record Tabela(string[] Cabecalho, LinhaDoArquivo[] Linhas);

public sealed record LinhaDoArquivo(int Numero, string[] Celulas);

/// <summary>O arquivo não dá para ler. A mensagem já é a que a pessoa vai ver.</summary>
public sealed class ArquivoException(string mensagem) : Exception(mensagem);
