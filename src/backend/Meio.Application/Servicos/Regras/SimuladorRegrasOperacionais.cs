using System.Text.Json.Serialization;
using Meio.Domain.Regras;

namespace Meio.Application.Servicos.Regras;

/// <summary>Apresenta as avaliações operacionais e a revisão usada na simulação.</summary>
public sealed class SimuladorRegrasOperacionais(ConjuntoRegrasNegocio regras, RegrasOperacionais regrasOperacionais)
{
    public SimulacaoAgendamentoNota AvaliarAgendamentoNota(
        DateOnly mes,
        int? diaDoMes,
        DateOnly dataAvaliacao,
        DateOnly? dataPrestacao,
        bool pausado,
        bool procuracaoConfirmada,
        bool contaPermiteEmissao)
    {
        var avaliacao = regrasOperacionais.AvaliarAgendamentoNota(
            mes, diaDoMes, dataAvaliacao, dataPrestacao, pausado, procuracaoConfirmada, contaPermiteEmissao);

        return new(regras.Revisao, avaliacao.DataProgramada, avaliacao.DataLembrete, avaliacao.Situacao);
    }

    public SimulacaoAssinatura AvaliarAssinatura(
        bool conviteAtivo,
        SituacaoPagamentoAssinatura situacaoPagamento,
        DateOnly dataAvaliacao,
        DateOnly? vencimentoEmAberto)
    {
        var avaliacao = regrasOperacionais.AvaliarAssinatura(
            conviteAtivo,
            situacaoPagamento,
            dataAvaliacao,
            vencimentoEmAberto);
        return new(regras.Revisao, avaliacao.Acesso, avaliacao.IndicariaAviso, avaliacao.IndicariaSuspensaoEmissao,
            avaliacao.DiasDeAtraso);
    }
}

public sealed record SimulacaoAgendamentoNota(
    [property: JsonPropertyName("revision")]
    string Revisao,
    [property: JsonPropertyName("scheduledDate")]
    DateOnly DataProgramada,
    [property: JsonPropertyName("reminderDate")]
    DateOnly DataLembrete,
    [property: JsonPropertyName("status")]
    SituacaoAgendamentoNota Situacao);

public sealed record SimulacaoAssinatura(
    [property: JsonPropertyName("revision")]
    string Revisao,
    [property: JsonPropertyName("access")]
    AcessoAssinatura Acesso,
    [property: JsonPropertyName("wouldWarn")]
    bool IndicariaAviso,
    [property: JsonPropertyName("wouldSuspendIssuance")]
    bool IndicariaSuspensaoEmissao,
    [property: JsonPropertyName("daysPastDue")]
    int? DiasDeAtraso);
