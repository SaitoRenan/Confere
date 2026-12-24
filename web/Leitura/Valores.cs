using System.Globalization;
using System.Text.RegularExpressions;

namespace Confere.Leitura;

/// <summary>O que saiu de uma célula: o valor certo, ou o que está errado e, quando dá para adivinhar, como arrumar.</summary>
public readonly record struct Lido<T>(T? Valor, string? Erro = null, string? Sugestao = null)
{
    public bool Certa => Erro is null;
}

/// <summary>Transforma o texto de uma célula em data, número ou documento, com as regras do Brasil.</summary>
public static partial class Valores
{
    private static readonly CultureInfo Br = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly string[] Meses =
        ["janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"];

    public static Lido<DateOnly> Data(string texto)
    {
        var m = DiaMesAno().Match(texto);
        var anoPrimeiro = !m.Success;
        if (anoPrimeiro) m = AnoMesDia().Match(texto);
        if (!m.Success) return new(default, "Não é uma data. Escreva como 05/03/2026.");

        int dia = Parte("dia"), mes = Parte("mes"), ano = Parte("ano");
        if (m.Groups["ano"].Length == 2)
            return new(default, "O ano precisa de quatro números.", Montar(ano + (ano < 50 ? 2000 : 1900), mes, dia)); // 85 é 1985, 26 é 2026
        if (ano is < 1900 or > 2100) return new(default, $"O ano {ano} não faz sentido aqui.");
        if (mes is < 1 or > 12)
            // 02/25/2026 é o jeito dos Estados Unidos: mês antes do dia.
            return new(default, $"Não existe mês {mes}.", anoPrimeiro ? null : Montar(ano, dia, mes));
        if (dia < 1 || dia > DateTime.DaysInMonth(ano, mes))
            return new(default, dia > 31 || dia < 1 ? $"Não existe dia {dia}." : $"{Maiuscula(Meses[mes - 1])} de {ano} não tem dia {dia}.");
        return new(new DateOnly(ano, mes, dia));

        int Parte(string nome) => int.Parse(m.Groups[nome].ValueSpan, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Aceita 1.234,56 e 1234.56. Quando há os dois sinais, o último é o decimal. Sozinho, o ponto só separa milhar se
    /// depois dele vierem grupos de três: "75.000" é setenta e cinco mil, "75.5" é setenta e cinco e meio.
    /// </summary>
    public static Lido<decimal?> Numero(string texto)
    {
        if (Cientifico().IsMatch(texto)) return new(null, Estragado);
        var limpo = Moeda().Replace(texto, "");
        if (limpo.Length == 0 || !SoNumero().IsMatch(limpo))
        {
            // Letra O no lugar do zero: na tela quase não dá para ver.
            var semLetra = limpo.Replace('O', '0').Replace('o', '0');
            return semLetra != limpo && SoNumero().IsMatch(semLetra)
                ? new(null, "Tem letra O no lugar de zero.", semLetra) : new(null, "Não é um número.");
        }

        int virgula = limpo.LastIndexOf(','), ponto = limpo.LastIndexOf('.');
        var decimalEhVirgula = virgula > ponto || (virgula < 0 && GruposDeMilhar().IsMatch(limpo));
        var (milhar, separador) = decimalEhVirgula ? ('.', ',') : (',', '.');
        var normal = limpo.Replace(milhar.ToString(), "").Replace(separador, '.');
        return decimal.TryParse(normal, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n)
            ? new(n) : new(null, "Não é um número.");
    }

    public static Lido<string> Cpf(string texto)
    {
        if (Cientifico().IsMatch(texto)) return new(null, Estragado);
        var n = SoDigitos(texto);
        if (n.Length is 9 or 10 && CpfCerto(n.PadLeft(11, '0')))
            return new(null, "Faltam números. O Excel apaga o zero do começo.", FormatarCpf(n.PadLeft(11, '0')));
        if (n.Length != 11) return new(null, $"CPF tem 11 números. Este tem {n.Length}.");
        return CpfCerto(n) ? new(FormatarCpf(n)) : new(null, "Este CPF não existe: os dois últimos números não batem.");
    }

    public static Lido<string> Cep(string texto)
    {
        var n = SoDigitos(texto);
        if (n.Length == 7) return new(null, "Falta um número. O Excel apaga o zero do começo.", $"0{n[..4]}-{n[4..]}");
        return n.Length == 8 ? new($"{n[..5]}-{n[5..]}") : new(null, $"CEP tem 8 números. Este tem {n.Length}.");
    }

    public static Lido<string> Telefone(string texto)
    {
        if (Cientifico().IsMatch(texto)) return new(null, Estragado);
        var n = SoDigitos(texto);
        if (n.Length is 12 or 13 && n.StartsWith("55")) n = n[2..]; // +55 na frente
        return n.Length switch
        {
            8 or 9 => new($"{n[..^4]}-{n[^4..]}"),
            10 or 11 => new($"({n[..2]}) {n[2..^4]}-{n[^4..]}"),
            _ => new(null, $"Telefone tem de 8 a 11 números. Este tem {n.Length}."),
        };
    }

    public static string Escrever(DateOnly data) => data.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    /// <summary>Para ler, com ponto de milhar: 98.500,00. No arquivo vai sem ele, que é como todo programa entende.</summary>
    public static string ParaLer(decimal dinheiro) => dinheiro.ToString("#,0.00", Br);
    public static string Escrever(decimal numero, bool dinheiro) => numero.ToString(dinheiro ? "0.00" : "0.##", Br);

    /// <summary>Os dois últimos números do CPF saem de uma conta com os nove primeiros.</summary>
    public static bool CpfCerto(string numeros)
    {
        if (numeros.Length != 11 || numeros.Distinct().Count() == 1) return false; // 111.111.111-11 passa na conta, mas não vale
        return Digito(9) == numeros[9] - '0' && Digito(10) == numeros[10] - '0';

        // Cada número vezes um peso que vai caindo até 2. Soma tudo e olha o resto por 11.
        int Digito(int ate)
        {
            var soma = 0;
            for (var i = 0; i < ate; i++) soma += (numeros[i] - '0') * (ate + 1 - i);
            return soma * 10 % 11 % 10;
        }
    }

    private const string Estragado = "O Excel transformou este número em conta. No Excel, formate a coluna como Texto e digite de novo.";

    private static string FormatarCpf(string n) => $"{n[..3]}.{n[3..6]}.{n[6..9]}-{n[9..]}";
    private static string SoDigitos(string texto) => new([.. texto.Where(char.IsAsciiDigit)]);
    private static string Maiuscula(string texto) => char.ToUpper(texto[0], Br) + texto[1..];

    private static string? Montar(int ano, int mes, int dia) =>
        mes is >= 1 and <= 12 && dia >= 1 && dia <= DateTime.DaysInMonth(ano, mes) ? Escrever(new DateOnly(ano, mes, dia)) : null;

    [GeneratedRegex(@"^(?<dia>\d{1,2})[/.\-](?<mes>\d{1,2})[/.\-](?<ano>\d{4}|\d{2})( \d{1,2}:\d{2}(:\d{2})?)?$")]
    private static partial Regex DiaMesAno();

    [GeneratedRegex(@"^(?<ano>\d{4})[/.\-](?<mes>\d{1,2})[/.\-](?<dia>\d{1,2})([ T]\d{1,2}:\d{2}(:\d{2})?)?$")]
    private static partial Regex AnoMesDia();

    [GeneratedRegex(@"^\d([.,]\d+)?E\+?\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex Cientifico();

    [GeneratedRegex(@"R\$|\s", RegexOptions.IgnoreCase)]
    private static partial Regex Moeda();

    [GeneratedRegex(@"^-?\d[\d.,]*$")]
    private static partial Regex SoNumero();

    [GeneratedRegex(@"^-?\d{1,3}(\.\d{3})+$")]
    private static partial Regex GruposDeMilhar();
}
