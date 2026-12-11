using Meio.Domain.Regras;

namespace Meio.Application.Dtos.Mei;

/// <summary>Competências acompanhadas na simulação para o ano selecionado.</summary>
public sealed record AnoDasSimuladoDto(
    DateOnly CompetenciaEmDestaque,
    int PrimeiroAno,
    int UltimoAno,
    IReadOnlyList<CompetenciaDasSimuladaDto> Competencias);

/// <summary>Situação de uma competência e resultados das consultas simuladas.</summary>
public sealed record CompetenciaDasSimuladaDto(
    DateOnly MesReferencia,
    DateOnly Hoje,
    SituacaoDas Situacao,
    SituacaoVerificacaoDasSimulada Verificacao,
    DateTimeOffset? UltimaVerificacaoEm,
    DateOnly? DataPagamento,
    bool PagamentoSimuladoNoBanco,
    IReadOnlyList<GuiaDasSimuladaDto> Guias);

/// <summary>Uma versão imutável de guia de teste.</summary>
public sealed record GuiaDasSimuladaDto(
    Guid Id, decimal Valor, DateOnly Vencimento, DateOnly LimiteAcolhimento, bool GeradaAutomaticamente);

/// <summary>Guia que o titular estava visualizando ao solicitar uma nova versão.</summary>
public sealed record RequisicaoGuiaDasSimulada(Guid? GuiaAnteriorId);

/// <summary>Resultado da última verificação do pagamento simulado.</summary>
public enum SituacaoVerificacaoDasSimulada
{
    NaoSolicitada,
    NaoLocalizado,
    Confirmado
}
