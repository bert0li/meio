namespace Meio.Domain.Regras;

/// <summary>Parâmetros versionados usados para simular regras em revisão.</summary>
public sealed class ConjuntoRegrasNegocio
{
    public string Revisao { get; init; } = "";
    public Dictionary<int, RegrasAnoFiscal> AnosFiscais { get; init; } = [];
    public int PercentualAvisoFaturamento
    {
        get; init;
    }
    public int PercentualLimiteFaturamento
    {
        get; init;
    }
    public int PercentualExcessoFaturamento
    {
        get; init;
    }
    public int DiasAvisoAssinatura
    {
        get; init;
    }
    public int DiasSuspensaoAssinatura
    {
        get; init;
    }
    public int DiaVencimentoDas
    {
        get; init;
    }
    public int MesVencimentoDeclaracaoAnual
    {
        get; init;
    }
    public int DiaVencimentoDeclaracaoAnual
    {
        get; init;
    }

    public bool EhValido() =>
        !string.IsNullOrWhiteSpace(Revisao) &&
        AnosFiscais.Count > 0 &&
        AnosFiscais.All(item => item.Key is >= 2000 and <= 9998 && item.Value.EhValido()) &&
        PercentualAvisoFaturamento is > 0 and < 100 &&
        PercentualLimiteFaturamento == 100 &&
        PercentualExcessoFaturamento > PercentualLimiteFaturamento &&
        DiasAvisoAssinatura > 0 &&
        DiasSuspensaoAssinatura > DiasAvisoAssinatura &&
        DiaVencimentoDas is >= 1 and <= 28 &&
        MesVencimentoDeclaracaoAnual is >= 1 and <= 12 &&
        DiaVencimentoDeclaracaoAnual >= 1 &&
        DiaVencimentoDeclaracaoAnual <= DateTime.DaysInMonth(2001, MesVencimentoDeclaracaoAnual);
}

/// <summary>Parâmetros fiscais de um ano-calendário sujeitos a revisão contábil.</summary>
public sealed record RegrasAnoFiscal
{
    public decimal LimiteAnualFaturamento
    {
        get; init;
    }
    public decimal LimiteMensalAnoAbertura
    {
        get; init;
    }
    public int MaximoEmpregados { get; init; } = -1;

    internal bool EhValido() =>
        LimiteAnualFaturamento > 0 &&
        LimiteMensalAnoAbertura > 0 &&
        LimiteMensalAnoAbertura <= LimiteAnualFaturamento &&
        MaximoEmpregados >= 0;

    internal decimal ObterLimiteFaturamento(DateOnly dataAbertura, int ano) =>
        dataAbertura.Year == ano
            ? LimiteMensalAnoAbertura * (13 - dataAbertura.Month)
            : LimiteAnualFaturamento;
}
