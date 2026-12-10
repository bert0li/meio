using System.Text.RegularExpressions;

namespace Meio.Application.Validacoes.Mei;

public static partial class ValidadorCnpj
{
    [GeneratedRegex("^[A-Z0-9]{12}[0-9]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex FormatoCnpj();

    public static string Normalizar(string valor)
    {
        return valor.Trim().Replace(".", "").Replace("-", "").Replace("/", "").ToUpperInvariant();
    }

    public static bool EhValido(string valor)
    {
        if (!FormatoCnpj().IsMatch(valor) || valor.All(caractere => caractere == valor[0]))
        {
            return false;
        }

        return CalcularDigito(valor.AsSpan(0, 12)) == valor[12] - '0'
            && CalcularDigito(valor.AsSpan(0, 13)) == valor[13] - '0';
    }

    private static int CalcularDigito(ReadOnlySpan<char> trecho)
    {
        var peso = 2;
        var soma = 0;

        for (var indice = trecho.Length - 1; indice >= 0; indice--)
        {
            soma += (trecho[indice] - '0') * peso;
            peso = peso == 9 ? 2 : peso + 1;
        }

        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
