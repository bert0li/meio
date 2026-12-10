using System.Text.Json.Serialization;

namespace Meio.Domain.Regras;

/// <summary>Avalia o agendamento de notas e o acesso à assinatura.</summary>
public sealed class RegrasOperacionais(ConjuntoRegrasNegocio regras)
{
    public AvaliacaoAgendamentoNota AvaliarAgendamentoNota(
        DateOnly mes,
        int? diaDoMes,
        DateOnly dataAvaliacao,
        DateOnly? dataPrestacao,
        bool pausado,
        bool procuracaoConfirmada,
        bool contaPermiteEmissao)
    {
        var dataProgramada = new DateOnly(mes.Year, mes.Month,
            diaDoMes ?? DateTime.DaysInMonth(mes.Year, mes.Month));

        var situacao = true switch
        {
            _ when pausado => SituacaoAgendamentoNota.Pausado,
            _ when !procuracaoConfirmada => SituacaoAgendamentoNota.ProcuracaoObrigatoria,
            _ when !contaPermiteEmissao => SituacaoAgendamentoNota.AcessoDaContaObrigatorio,
            _ when dataAvaliacao < dataProgramada => SituacaoAgendamentoNota.Programado,
            _ when dataAvaliacao > dataProgramada => SituacaoAgendamentoNota.ExecucaoAtrasadaRequerRevisao,
            _ when dataPrestacao is null || dataPrestacao > dataAvaliacao =>
                SituacaoAgendamentoNota.DataPrestacaoRequerRevisao,
            _ => SituacaoAgendamentoNota.ProntoParaRevisao
        };

        return new(dataProgramada, dataProgramada.AddDays(-1), situacao);
    }

    public AvaliacaoAssinatura AvaliarAssinatura(
        bool conviteAtivo,
        SituacaoPagamentoAssinatura situacaoPagamento,
        DateOnly dataAvaliacao,
        DateOnly? vencimentoEmAberto)
    {
        if (conviteAtivo || situacaoPagamento == SituacaoPagamentoAssinatura.Confirmado)
        {
            return new(AcessoAssinatura.Disponivel, false, false, null);
        }

        if (situacaoPagamento != SituacaoPagamentoAssinatura.NaoPago || vencimentoEmAberto is null)
        {
            return new(AcessoAssinatura.PagamentoRequerRevisao, false, false, null);
        }

        int diasDeAtraso = Math.Max(0, dataAvaliacao.DayNumber - vencimentoEmAberto.Value.DayNumber);
        return new(AcessoAssinatura.PagamentoRequerRevisao,
            diasDeAtraso >= regras.DiasAvisoAssinatura, diasDeAtraso >= regras.DiasSuspensaoAssinatura,
            diasDeAtraso);
    }
}

public sealed record AvaliacaoAgendamentoNota(
    DateOnly DataProgramada,
    DateOnly DataLembrete,
    SituacaoAgendamentoNota Situacao);

public enum SituacaoAgendamentoNota
{
    [JsonStringEnumMemberName("Paused")]
    Pausado,

    [JsonStringEnumMemberName("AuthorizationRequired")]
    ProcuracaoObrigatoria,

    [JsonStringEnumMemberName("AccountAccessRequired")]
    AcessoDaContaObrigatorio,

    [JsonStringEnumMemberName("Scheduled")]
    Programado,

    [JsonStringEnumMemberName("LateExecutionRequiresReview")]
    ExecucaoAtrasadaRequerRevisao,

    [JsonStringEnumMemberName("ServiceDateRequiresReview")]
    DataPrestacaoRequerRevisao,

    [JsonStringEnumMemberName("ReadyForReview")]
    ProntoParaRevisao
}

public enum SituacaoPagamentoAssinatura
{
    [JsonStringEnumMemberName("None")]
    SemPagamento,

    [JsonStringEnumMemberName("Processing")]
    EmProcessamento,

    [JsonStringEnumMemberName("Confirmed")]
    Confirmado,

    [JsonStringEnumMemberName("Unpaid")]
    NaoPago,

    [JsonStringEnumMemberName("Refunded")]
    Estornado,

    [JsonStringEnumMemberName("Cancelled")]
    Cancelado
}

public sealed record AvaliacaoAssinatura(
    AcessoAssinatura Acesso,
    bool IndicariaAviso,
    bool IndicariaSuspensaoEmissao,
    int? DiasDeAtraso);

public enum AcessoAssinatura
{
    [JsonStringEnumMemberName("Available")]
    Disponivel,

    [JsonStringEnumMemberName("RequiresPaymentReview")]
    PagamentoRequerRevisao
}
