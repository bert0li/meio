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

    /// <summary>
    /// Data a partir da qual a receita da nota conta pela data de emissão (Resolução CGSN 140/2018, art. 2º,
    /// §§ 8º e 9º-A, conforme o documento de ajustes de 19/12/2026).
    /// </summary>
    public DateOnly InicioRegraDataEmissao
    {
        get; init;
    }

    /// <summary>Dias sem expediente bancário além de sábado e domingo, mantidos pela operação.</summary>
    public CalendarioBancario DiasSemExpedienteBancario { get; init; } = new();

    public int DiasAvisoVencimentoDas
    {
        get; init;
    }

    public int DiasAvisoVencimentoProcuracao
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
        DiaVencimentoDeclaracaoAnual <= DateTime.DaysInMonth(2001, MesVencimentoDeclaracaoAnual) &&
        InicioRegraDataEmissao != default &&
        DiasSemExpedienteBancario.EhValido() &&
        DiasAvisoVencimentoDas >= 0 &&
        DiasAvisoVencimentoProcuracao >= 0;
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

    /// <summary>
    /// Limite do ano. No ano de abertura, é o limite mensal vezes os meses de atividade, contando o mês de
    /// abertura inteiro, e nunca passa do limite anual (abertura em janeiro de 2027 dá R$ 110.000,00, e não
    /// 12 × R$ 9.166,67).
    /// </summary>
    internal decimal ObterLimiteFaturamento(DateOnly dataAbertura, int ano) =>
        dataAbertura.Year == ano
            ? Math.Min(LimiteMensalAnoAbertura * (13 - dataAbertura.Month), LimiteAnualFaturamento)
            : LimiteAnualFaturamento;
}

/// <summary>
/// Tabela de dias sem expediente bancário. Sábado e domingo ficam no código. As datas fixas valem para todos os
/// anos (formato MM-dd); as datas móveis são informadas por ano.
/// </summary>
public sealed class CalendarioBancario
{
    public List<string> DatasFixas { get; init; } = [];
    public Dictionary<int, List<DateOnly>> DatasMoveis { get; init; } = [];

    internal bool EhValido() => DatasFixas.All(item => TentarLerDataFixa(item, out _, out _));

    public bool TemExpediente(DateOnly data)
    {
        if (data.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return false;
        }

        if (DatasMoveis.TryGetValue(data.Year, out var moveis) && moveis.Contains(data))
        {
            return false;
        }

        return !DatasFixas.Any(item => TentarLerDataFixa(item, out var mes, out var dia)
            && mes == data.Month && dia == data.Day);
    }

    /// <summary>Retorna a própria data, se houver expediente, ou o primeiro dia com expediente depois dela.</summary>
    public DateOnly PrimeiroDiaComExpediente(DateOnly data)
    {
        while (!TemExpediente(data))
        {
            data = data.AddDays(1);
        }

        return data;
    }

    private static bool TentarLerDataFixa(string valor, out int mes, out int dia)
    {
        mes = 0;
        dia = 0;
        var partes = valor.Split('-');
        return partes.Length == 2 && int.TryParse(partes[0], out mes) && int.TryParse(partes[1], out dia)
            && mes is >= 1 and <= 12 && dia >= 1 && dia <= DateTime.DaysInMonth(2000, mes);
    }
}
