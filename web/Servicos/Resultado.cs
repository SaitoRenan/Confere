using Confere.Modelos;

namespace Confere.Servicos;

/// <summary>Erro tira a linha do relatório. Dúvida só pede uma olhada.</summary>
public enum Gravidade { Erro, Duvida }

/// <summary>Uma marca na planilha. Sem célula, o problema é da linha inteira.</summary>
public sealed record Achado(int Linha, int? Celula, Gravidade Gravidade, string Mensagem, string? Sugestao = null);

/// <summary>O que cada coluna do arquivo virou. Sem id, o modelo não conhece a coluna e ela passa direto.</summary>
public sealed record ColunaLida(string? Id, string Nome, Tipo? Tipo);

/// <summary>Um pedaço do gráfico: um mês, um vendedor, um sabor.</summary>
public sealed record Fatia(string Nome, int Linhas, decimal Valor);
public sealed record Grupo(string Nome, Fatia[] Fatias);
public sealed record Relatorio(bool EmDinheiro, Numero[] Numeros, Fatia[] Meses, Grupo[] Grupos);

public sealed record Resultado(
    ColunaLida[] Colunas, string[] Faltando, Achado[] Achados, int LinhasCertas, int LinhasComErro, Relatorio? Relatorio);
