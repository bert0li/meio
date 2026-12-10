namespace Meio.Application.Validacoes.Mei;

public static class ValidadorNotaMei
{
    public static bool MunicipioValido(string codigo)
    {
        return codigo.Length == 7 && codigo.All(char.IsAsciiDigit);
    }

    public static bool TributacaoValida(string codigo)
    {
        return codigo.Length == 6 && codigo.All(char.IsAsciiDigit);
    }

    public static bool ValorValido(decimal valor)
    {
        return valor is > 0 and <= 99_999_999_999_999_999.99m && decimal.Round(valor, 2) == valor;
    }

    public static bool DiaAgendamentoValido(int? dia)
    {
        return dia is null or (>= 1 and <= 28);
    }
}
