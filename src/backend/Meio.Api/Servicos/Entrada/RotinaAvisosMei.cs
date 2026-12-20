using System.Globalization;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Entrada;

/// <summary>
/// Rotina diária que gera e encerra os avisos por condição (item 4.1 do documento de ajustes). Avisos de evento
/// (nota emitida em mês diferente, retificação) nascem no próprio evento e são encerrados pela operação.
/// </summary>
internal sealed class RotinaAvisosMei(
    ContextoBancoMeio banco,
    ServicoAvisosMei avisos,
    ConsultasIndicadoresPainelMei indicadores,
    RegrasFiscais fiscais,
    ConjuntoRegrasNegocio regras)
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("pt-BR");

    public async Task ExecutarAsync(CancellationToken cancelamento)
    {
        var empresas = await banco.Set<Empresa>().AsNoTracking().Where(item => item.RegimeFiscal == RegimeFiscal.Mei)
            .Select(item => item.Id).ToListAsync(cancelamento);
        foreach (var empresaId in empresas)
        {
            await ExecutarAsync(empresaId, cancelamento);
            banco.ChangeTracker.Clear();
        }
    }

    public async Task ExecutarAsync(Guid empresaId, CancellationToken cancelamento)
    {
        var empresa = await banco.Set<Empresa>().AsNoTracking().SingleAsync(item => item.Id == empresaId, cancelamento);
        var hoje = indicadores.Hoje;
        await LimiteAsync(empresa, hoje, cancelamento);
        await DasAsync(empresaId, hoje, cancelamento);
        await NotasAsync(empresaId, cancelamento);
        await ProcuracoesAsync(empresaId, hoje, cancelamento);
        await DeclaracaoAsync(empresa, hoje, cancelamento);
        await TomadorUnicoAsync(empresaId, hoje, cancelamento);
        await TransicaoAsync(empresa, hoje, cancelamento);
        await banco.SaveChangesAsync(cancelamento);
    }

    private async Task LimiteAsync(Empresa empresa, DateOnly hoje, CancellationToken cancelamento)
    {
        var ano = hoje.Year.ToString(CultureInfo.InvariantCulture);
        foreach (var codigo in new[] { CodigosAviso.Limite80, CodigosAviso.Limite100, CodigosAviso.Limite120 })
        {
            await avisos.EncerrarForaDeAsync(empresa.Id, codigo, [ano], cancelamento);
        }

        var avaliacao = (await indicadores.FaturamentoAsync(empresa, hoje.Year, cancelamento)).Avaliacao;
        if (avaliacao.Percentual is not { } percentual || avaliacao.Limite is not { } limite)
        {
            return;
        }

        if (percentual >= regras.PercentualAvisoFaturamento)
        {
            await avisos.GarantirAsync(empresa.Id, CodigosAviso.Limite80, ano, GravidadeAviso.Atencao,
                $"Seu faturamento de {ano} chegou a {regras.PercentualAvisoFaturamento}% do limite do MEI "
                + $"({TextosAvisoMei.Moeda(avaliacao.FaturamentoRegistrado)} de {TextosAvisoMei.Moeda(limite)}).",
                "empresa", cancelamento);
        }

        var texto = TextosAvisoMei.Excesso(avaliacao.Excesso);
        if (percentual > regras.PercentualLimiteFaturamento && texto is not null)
        {
            await avisos.GarantirAsync(empresa.Id, CodigosAviso.Limite100, ano, GravidadeAviso.Critico, texto,
                "empresa", cancelamento);
        }

        if (percentual > regras.PercentualExcessoFaturamento && texto is not null)
        {
            await avisos.GarantirAsync(empresa.Id, CodigosAviso.Limite120, ano, GravidadeAviso.Critico, texto,
                "empresa", cancelamento);
        }
    }

    private async Task DasAsync(Guid empresaId, DateOnly hoje, CancellationToken cancelamento)
    {
        var competencias = await banco.Set<CompetenciaDas>().AsNoTracking().Where(item => item.EmpresaId == empresaId)
            .ToListAsync(cancelamento);
        var guias = await banco.Set<GuiaDas>().AsNoTracking().Where(item => item.EmpresaId == empresaId)
            .ToListAsync(cancelamento);
        var pagas = await banco.Set<PagamentoDas>().AsNoTracking().Where(item => item.EmpresaId == empresaId)
            .Select(item => item.CompetenciaDasId).ToListAsync(cancelamento);
        var abertas = new List<string>();
        foreach (var competencia in competencias)
        {
            var referencia = competencia.MesReferencia.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            var guia = guias.Where(item => item.CompetenciaDasId == competencia.Id)
                .OrderByDescending(item => item.ObtidaEm).FirstOrDefault();
            if (guia is null || pagas.Contains(competencia.Id))
            {
                continue;
            }

            abertas.Add(referencia);
            var mes = competencia.MesReferencia.ToString("MMMM 'de' yyyy", Cultura);
            var vencimento = guia.Vencimento.ToString("dd/MM/yyyy", Cultura);
            await avisos.GarantirAsync(empresaId, CodigosAviso.DasDisponivel, referencia, GravidadeAviso.Informativo,
                $"A guia do DAS de {mes} está disponível. Vencimento em {vencimento}.", "das", cancelamento);
            if (hoje > guia.Vencimento)
            {
                await avisos.GarantirAsync(empresaId, CodigosAviso.DasVencido, referencia, GravidadeAviso.Critico,
                    $"O DAS de {mes} venceu em {vencimento} e o pagamento não foi confirmado.", "das", cancelamento);
            }
            else if (hoje >= guia.Vencimento.AddDays(-regras.DiasAvisoVencimentoDas))
            {
                await avisos.GarantirAsync(empresaId, CodigosAviso.DasPertoDoVencimento, referencia,
                    GravidadeAviso.Atencao, $"O DAS de {mes} vence em {vencimento}.", "das", cancelamento);
            }
        }

        foreach (var codigo in new[] { CodigosAviso.DasDisponivel, CodigosAviso.DasPertoDoVencimento, CodigosAviso.DasVencido })
        {
            await avisos.EncerrarForaDeAsync(empresaId, codigo, abertas, cancelamento);
        }
    }

    private async Task NotasAsync(Guid empresaId, CancellationToken cancelamento)
    {
        var pedidos = await banco.Set<PedidoNotaFiscal>().AsNoTracking().Where(item => item.EmpresaId == empresaId
                && (item.Situacao == SituacaoPedidoNotaFiscal.Rejeitado
                    || item.Situacao == SituacaoPedidoNotaFiscal.AguardandoAutorizacao))
            .Select(item => new { item.Id, item.Situacao, item.NomeTomadorNaEmissao, item.Valor })
            .ToListAsync(cancelamento);
        var rejeitadas = new List<string>();
        var retidas = new List<string>();
        foreach (var pedido in pedidos)
        {
            var referencia = pedido.Id.ToString("N");
            var descricao = $"{pedido.NomeTomadorNaEmissao}, {TextosAvisoMei.Moeda(pedido.Valor)}";
            if (pedido.Situacao == SituacaoPedidoNotaFiscal.Rejeitado)
            {
                rejeitadas.Add(referencia);
                await avisos.GarantirAsync(empresaId, CodigosAviso.NotaRejeitada, referencia, GravidadeAviso.Critico,
                    $"O emissor rejeitou a nota de {descricao}. Corrija ou descarte o pedido em Notas.", "notas",
                    cancelamento);
            }
            else
            {
                retidas.Add(referencia);
                await avisos.GarantirAsync(empresaId, CodigosAviso.NotaRetida, referencia, GravidadeAviso.Atencao,
                    $"A nota de {descricao} foi retida. Confirme ou descarte o envio em Notas.", "notas", cancelamento);
            }
        }

        await avisos.EncerrarForaDeAsync(empresaId, CodigosAviso.NotaRejeitada, rejeitadas, cancelamento);
        await avisos.EncerrarForaDeAsync(empresaId, CodigosAviso.NotaRetida, retidas, cancelamento);
    }

    private async Task ProcuracoesAsync(Guid empresaId, DateOnly hoje, CancellationToken cancelamento)
    {
        var procuracoes = await banco.Set<AutorizacaoFiscal>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId).ToListAsync(cancelamento);
        foreach (var finalidade in Enum.GetValues<FinalidadeAutorizacaoFiscal>())
        {
            var referencia = finalidade.ToString();
            var daFinalidade = procuracoes.Where(item => item.Finalidade == finalidade).ToList();
            var valida = daFinalidade.Where(item => ServicoProcuracoesMei.ValidaEm(item, hoje))
                .OrderByDescending(item => item.ValidaAte ?? DateOnly.MaxValue).FirstOrDefault();
            var nome = finalidade == FinalidadeAutorizacaoFiscal.EmissaoNotaFiscal
                ? "emissão de NFS-e" : "consulta de pagamento do DAS";
            if (valida is null && daFinalidade.Count > 0)
            {
                await avisos.GarantirAsync(empresaId, CodigosAviso.ProcuracaoInvalida, referencia, GravidadeAviso.Critico,
                    $"A procuração para {nome} venceu ou foi revogada. Registre uma nova procuração.", "procuracoes",
                    cancelamento);
            }
            else
            {
                await avisos.EncerrarAsync(empresaId, CodigosAviso.ProcuracaoInvalida, referencia, cancelamento);
            }

            if (valida?.ValidaAte is { } validade && validade <= hoje.AddDays(regras.DiasAvisoVencimentoProcuracao))
            {
                await avisos.GarantirAsync(empresaId, CodigosAviso.ProcuracaoPertoDoVencimento, referencia,
                    GravidadeAviso.Atencao, $"A procuração para {nome} vence em {validade:dd/MM/yyyy}.", "procuracoes",
                    cancelamento);
            }
            else
            {
                await avisos.EncerrarAsync(empresaId, CodigosAviso.ProcuracaoPertoDoVencimento, referencia,
                    cancelamento);
            }
        }
    }

    private async Task DeclaracaoAsync(Empresa empresa, DateOnly hoje, CancellationToken cancelamento)
    {
        var anoReferencia = hoje.Year - 1;
        var referencia = anoReferencia.ToString(CultureInfo.InvariantCulture);
        if (empresa.DataAbertura.Year > anoReferencia)
        {
            return;
        }

        var entregue = await banco.Set<DeclaracaoAnual>().AnyAsync(item => item.EmpresaId == empresa.Id
            && item.AnoReferencia == anoReferencia && item.TransmitidaEm != null, cancelamento);
        await avisos.EncerrarForaDeAsync(empresa.Id, CodigosAviso.DeclaracaoPendente, entregue ? [] : [referencia],
            cancelamento);
        await avisos.EncerrarForaDeAsync(empresa.Id, CodigosAviso.DeclaracaoEmAtraso, entregue ? [] : [referencia],
            cancelamento);
        if (entregue)
        {
            return;
        }

        var prazo = fiscais.ObterPrazoDeclaracao(anoReferencia, empresa.DataBaixa);
        if (hoje > prazo)
        {
            await avisos.EncerrarAsync(empresa.Id, CodigosAviso.DeclaracaoPendente, referencia, cancelamento);
            await avisos.GarantirAsync(empresa.Id, CodigosAviso.DeclaracaoEmAtraso, referencia, GravidadeAviso.Critico,
                $"A declaração anual de {anoReferencia} venceu em {prazo:dd/MM/yyyy} e não tem entrega registrada. "
                + "A entrega fora do prazo gera multa de 2% ao mês, limitada a 20%, com mínimo de R$ 50,00.",
                "declaracoes-anuais", cancelamento);
            return;
        }

        await avisos.GarantirAsync(empresa.Id, CodigosAviso.DeclaracaoPendente, referencia, GravidadeAviso.Atencao,
            $"A declaração anual de {anoReferencia} está pendente. O prazo é {prazo:dd/MM/yyyy}.", "declaracoes-anuais",
            cancelamento);
    }

    /// <summary>
    /// Um único tomador com nota mensal de valor fixo: há agendamento ativo e todas as notas do ano e os
    /// agendamentos ativos são do mesmo CNPJ.
    /// </summary>
    private async Task TomadorUnicoAsync(Guid empresaId, DateOnly hoje, CancellationToken cancelamento)
    {
        var agendados = await (from agenda in banco.Set<AgendamentoNotaFiscal>().AsNoTracking()
                               join tomador in banco.Set<Tomador>() on new
                               {
                                   agenda.EmpresaId,
                                   Id = agenda.TomadorId
                               }
                                   equals new
                                   {
                                       tomador.EmpresaId,
                                       tomador.Id
                                   }
                               where agenda.EmpresaId == empresaId && agenda.PausadoEm == null
                               select tomador.Cnpj).Distinct().ToListAsync(cancelamento);
        if (agendados.Count != 1)
        {
            return;
        }

        var inicioAno = new DateOnly(hoje.Year, 1, 1);
        var outros = await banco.Set<PedidoNotaFiscal>().AnyAsync(item => item.EmpresaId == empresaId
            && item.Situacao == SituacaoPedidoNotaFiscal.Autorizado && item.DataPrestacao >= inicioAno
            && item.DocumentoTomadorNaEmissao != agendados[0], cancelamento);
        if (!outros)
        {
            await avisos.GarantirAsync(empresaId, CodigosAviso.TomadorUnicoNotaFixa, agendados[0],
                GravidadeAviso.Atencao, TextosAvisoMei.TomadorUnico, "chamados", cancelamento, unicaVez: true);
        }
    }

    private async Task TransicaoAsync(Empresa empresa, DateOnly hoje, CancellationToken cancelamento)
    {
        if (hoje.Year != 2027 || empresa.DataAbertura.Year > 2026)
        {
            return;
        }

        var receita = (await indicadores.FaturamentoAsync(empresa, 2026, cancelamento)).Avaliacao.FaturamentoRegistrado;
        if (fiscais.AvaliarTransicao2027(receita) is not { } situacao || situacao == SituacaoTransicao2027.ContinuaMei)
        {
            return;
        }

        await avisos.GarantirAsync(empresa.Id, CodigosAviso.Transicao2026, "2026",
            situacao == SituacaoTransicao2027.ContinuaMeiSemPedido ? GravidadeAviso.Atencao : GravidadeAviso.Critico,
            TextosAvisoMei.Transicao(situacao, receita), "empresa", cancelamento, unicaVez: true);
    }
}

/// <summary>Executa a rotina de avisos uma vez por dia, no horário de Brasília.</summary>
/// <remarks>Desligue com <c>Avisos:RotinaDiaria=false</c> (testes automatizados).</remarks>
internal sealed class ProcessadorAvisosMei(
    IServiceScopeFactory escopos, IConfiguration configuracao, ILogger<ProcessadorAvisosMei> registro)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancelamento)
    {
        if (!configuracao.GetValue("Avisos:RotinaDiaria", true))
        {
            return;
        }

        DateOnly? ultimaExecucao = null;
        using var intervalo = new PeriodicTimer(TimeSpan.FromMinutes(10));
        do
        {
            await using var escopo = escopos.CreateAsyncScope();
            try
            {
                var hoje = escopo.ServiceProvider.GetRequiredService<ConsultasIndicadoresPainelMei>().Hoje;
                if (ultimaExecucao == hoje)
                {
                    continue;
                }

                await escopo.ServiceProvider.GetRequiredService<RotinaAvisosMei>().ExecutarAsync(cancelamento);
                ultimaExecucao = hoje;
            }
            catch (Exception erro) when (erro is not OperationCanceledException)
            {
                registro.LogWarning("Rotina de avisos adiada. Tipo: {Tipo}", erro.GetType().Name);
            }
        }
        while (await intervalo.WaitForNextTickAsync(cancelamento));
    }
}
