using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;

namespace Meio.Application.Servicos.Mei;

public sealed class ServicoDasMei(
    IRepositorioDaEmpresa<CompetenciaDas> competencias,
    IRepositorioDaEmpresa<GuiaDas> guias,
    IRepositorioDaEmpresa<PagamentoDas> pagamentos,
    RegrasFiscais regras,
    TimeProvider relogio)
{
    private static readonly TimeZoneInfo FusoBrasil = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    internal static DateOnly DataEmBrasilia(DateTimeOffset instante) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instante, FusoBrasil).DateTime);

    public async Task<ResumoDas?> ConsultarAsync(Guid empresaId, DateOnly mes, CancellationToken cancelamento)
    {
        var competencia = await competencias.BuscarPrimeiroAsync(
            empresaId,
            item => item.MesReferencia == mes,
            cancelamento);

        if (competencia is null)
        {
            return null;
        }

        var guia = await guias.BuscarMaisRecenteAsync(
            empresaId,
            item => item.CompetenciaDasId == competencia.Id,
            item => item.ObtidaEm,
            cancelamento);
        var pagamento = await pagamentos.BuscarMaisRecenteAsync(
            empresaId,
            item => item.CompetenciaDasId == competencia.Id,
            item => item.ConfirmadoEm,
            cancelamento);

        var hoje = DataEmBrasilia(relogio.GetUtcNow());
        var situacao = regras.AvaliarDas(mes, hoje, guia?.Vencimento, pagamento?.DataPagamento);
        return new ResumoDas(competencia, guia, pagamento, situacao);
    }
}

public sealed record ResumoDas(
    CompetenciaDas Competencia,
    GuiaDas? Guia,
    PagamentoDas? Pagamento,
    AvaliacaoDas Avaliacao);
