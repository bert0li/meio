using Meio.Application.Dtos.Mei;
using Meio.Application.Interfaces;
using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;

namespace Meio.Application.Servicos.Mei;

/// <summary>Emite guias de teste e separa o pagamento no banco da consulta no Meio.</summary>
public sealed class ServicoDasSimulado(
    IRepositorioCadastro cadastro,
    IRepositorioDasSimulado repositorio,
    IUnidadeDeTrabalho unidade,
    RegrasFiscais regras,
    TimeProvider relogio,
    IConsultaPagtowebSimulada pagtoweb)
{
    /// <summary>Consulta o histórico anual de competências concluídas da empresa.</summary>
    public async Task<ResultadoOperacao<AnoDasSimuladoDto>> ConsultarAnoAsync(
        Guid empresaId,
        int? ano,
        CancellationToken cancelamento)
    {
        var empresa = await cadastro.BuscarEmpresaAsync(empresaId, RegimeFiscal.Mei, cancelamento);
        if (empresa is null)
        {
            return ResultadoOperacao<AnoDasSimuladoDto>.Erro(FalhaOperacao.NaoEncontrado, "Empresa não encontrada.");
        }

        var hoje = ServicoDasMei.DataEmBrasilia(relogio.GetUtcNow());
        var ultimaCompetencia = CompetenciaAnterior(hoje);
        var primeiraCompetencia = InicioDoMes(empresa.DataAbertura);
        var menorAno = Math.Min(primeiraCompetencia.Year, ultimaCompetencia.Year);
        var anoSelecionado = ano ?? ultimaCompetencia.Year;
        if (anoSelecionado < menorAno || anoSelecionado > ultimaCompetencia.Year)
        {
            return ResultadoOperacao<AnoDasSimuladoDto>.Erro(
                FalhaOperacao.Invalido, "Escolha um ano com competências acompanhadas.");
        }

        var inicio = new DateOnly(anoSelecionado, 1, 1);
        var fim = inicio.AddYears(1);
        var eventos = await repositorio.ListarEventosAsync(empresaId, inicio, fim, cancelamento);
        var porMes = eventos.ToLookup(evento => evento.MesReferencia);
        var competencias = new List<CompetenciaDasSimuladaDto>();
        for (var mes = inicio; mes < fim && mes <= ultimaCompetencia; mes = mes.AddMonths(1))
        {
            if (mes >= primeiraCompetencia)
            {
                competencias.Add(Descrever(mes, hoje, porMes[mes].ToArray()));
            }
        }

        competencias.Reverse();
        return ResultadoOperacao<AnoDasSimuladoDto>.Sucesso(
            new(ultimaCompetencia, menorAno, ultimaCompetencia.Year, competencias));
    }

    /// <summary>Solicita uma guia inicial ou outra versão de uma guia vencida.</summary>
    public Task<ResultadoOperacao<CompetenciaDasSimuladaDto>> EmitirAsync(
        Guid empresaId,
        Guid usuarioId,
        DateOnly mes,
        Guid? guiaAnteriorId,
        CancellationToken cancelamento) =>
        EmitirGuiaAsync(empresaId, usuarioId, mes, guiaAnteriorId, cancelamento);

    /// <summary>Determina a competência mensal que pode ser gerada pela rotina.</summary>
    public DateOnly ObterCompetenciaAnterior() =>
        CompetenciaAnterior(ServicoDasMei.DataEmBrasilia(relogio.GetUtcNow()));

    /// <summary>Gera a guia inicial do mês anterior com a mesma proteção da emissão manual.</summary>
    public Task<ResultadoOperacao<CompetenciaDasSimuladaDto>> EmitirAutomaticamenteAsync(
        Guid empresaId,
        DateOnly mes,
        CancellationToken cancelamento) =>
        EmitirGuiaAsync(empresaId, null, mes, null, cancelamento);

    private Task<ResultadoOperacao<CompetenciaDasSimuladaDto>> EmitirGuiaAsync(
        Guid empresaId,
        Guid? usuarioId,
        DateOnly mes,
        Guid? guiaAnteriorId,
        CancellationToken cancelamento)
    {
        return OperarAsync(empresaId, usuarioId, mes, (novo, eventos, hoje) =>
        {
            var guias = eventos.Where(evento => evento.Tipo == TipoEventoDasSimulado.GuiaEmitida).ToArray();
            var guia = guias.LastOrDefault();
            if (guiaAnteriorId != guia?.Id)
            {
                return guias.Any(item => item.GuiaId == guiaAnteriorId)
                    ? ResultadoOperacao<EventoDasSimulado>.Sucesso(guia!)
                    : Conflito("A guia mudou. Atualize a competência antes de tentar novamente.");
            }

            if (eventos.Any(evento => evento.Tipo == TipoEventoDasSimulado.PagamentoConfirmado))
            {
                return Conflito("Esta competência já está paga na simulação.");
            }

            if (guia is not null && guia.LimiteAcolhimento >= hoje)
            {
                return ResultadoOperacao<EventoDasSimulado>.Sucesso(guia);
            }

            var vencimento = guia?.Vencimento ?? VencimentoSimulado(mes, hoje);
            var emAtraso = guia is not null && hoje > vencimento;
            return ResultadoOperacao<EventoDasSimulado>.Sucesso(novo(
                TipoEventoDasSimulado.GuiaEmitida,
                guia?.Id,
                vencimento,
                emAtraso ? hoje : vencimento,
                emAtraso ? 101.25m : 85m));
        }, cancelamento);
    }

    /// <summary>Registra o recebimento fictício no banco para a guia escolhida.</summary>
    public Task<ResultadoOperacao<CompetenciaDasSimuladaDto>> SimularBancoAsync(
        Guid empresaId,
        Guid usuarioId,
        DateOnly mes,
        Guid guiaId,
        CancellationToken cancelamento)
    {
        return OperarAsync(empresaId, usuarioId, mes, (novo, eventos, hoje) =>
        {
            var recebido = eventos.LastOrDefault(evento => evento.Tipo == TipoEventoDasSimulado.PagamentoNoBanco);
            if (recebido is not null)
            {
                return recebido.GuiaId == guiaId
                    ? ResultadoOperacao<EventoDasSimulado>.Sucesso(recebido)
                    : Conflito("Já existe um pagamento simulado nesta competência.");
            }

            if (eventos.Any(evento => evento.Tipo == TipoEventoDasSimulado.PagamentoConfirmado))
            {
                return Conflito("Esta competência já está paga na simulação.");
            }

            var guia = eventos.SingleOrDefault(evento => evento.Id == guiaId
                && evento.Tipo == TipoEventoDasSimulado.GuiaEmitida);
            if (guia is null || guia.LimiteAcolhimento < hoje)
            {
                return Conflito("Escolha uma guia de teste dentro do prazo de pagamento.");
            }

            return ResultadoOperacao<EventoDasSimulado>.Sucesso(
                novo(TipoEventoDasSimulado.PagamentoNoBanco, guia.Id, null, null, guia.Valor));
        }, cancelamento);
    }

    /// <summary>Consulta o banco simulado e atualiza a confirmação da competência.</summary>
    public Task<ResultadoOperacao<CompetenciaDasSimuladaDto>> VerificarAsync(
        Guid empresaId,
        Guid usuarioId,
        DateOnly mes,
        CancellationToken cancelamento)
    {
        return OperarAsync(empresaId, usuarioId, mes, (novo, eventos, _) =>
        {
            var confirmado = eventos.LastOrDefault(evento => evento.Tipo == TipoEventoDasSimulado.PagamentoConfirmado);
            if (confirmado is not null)
            {
                return ResultadoOperacao<EventoDasSimulado>.Sucesso(confirmado);
            }

            if (!eventos.Any(evento => evento.Tipo == TipoEventoDasSimulado.GuiaEmitida))
            {
                return Conflito("Gere a guia de teste antes de consultar o pagamento.");
            }

            var banco = eventos.LastOrDefault(evento => evento.Tipo == TipoEventoDasSimulado.PagamentoNoBanco);
            var tipo = banco is null
                ? TipoEventoDasSimulado.PagamentoNaoLocalizado
                : TipoEventoDasSimulado.PagamentoConfirmado;
            var anterior = eventos.LastOrDefault(evento => evento.Tipo == tipo);
            return ResultadoOperacao<EventoDasSimulado>.Sucesso(
                anterior ?? novo(tipo, banco?.GuiaId, null, null, banco?.Valor));
        }, cancelamento);
    }

    /// <summary>Consulta o exemplo do PAGTOWEB e concilia o pagamento com a guia atual.</summary>
    public Task<ResultadoOperacao<CompetenciaDasSimuladaDto>> ConciliarPagtowebAsync(
        Guid empresaId,
        Guid usuarioId,
        DateOnly mes,
        Guid guiaId,
        CancellationToken cancelamento)
    {
        return OperarAsync(empresaId, usuarioId, mes, (novo, eventos, hoje) =>
        {
            var guia = eventos.LastOrDefault(evento => evento.Tipo == TipoEventoDasSimulado.GuiaEmitida);
            if (guia is null || guia.Id != guiaId)
            {
                return Conflito("A guia mudou. Atualize a competência antes de consultar novamente.");
            }

            var confirmado = eventos.LastOrDefault(evento => evento.Tipo == TipoEventoDasSimulado.PagamentoConfirmado);
            if (confirmado is not null)
            {
                return ResultadoOperacao<EventoDasSimulado>.Sucesso(confirmado);
            }

            if (eventos.Any(evento => evento.Tipo == TipoEventoDasSimulado.PagamentoNoBanco))
            {
                return Conflito("Use Já paguei para consultar o recebimento registrado no banco simulado.");
            }

            var emissao = ServicoDasMei.DataEmBrasilia(guia.OcorridoEm);
            var data = pagtoweb.LocalizarPagamento(guia, emissao, hoje);
            if (data is null)
            {
                return Conflito("O exemplo do PAGTOWEB não retornou um pagamento compatível com esta guia.");
            }

            return ResultadoOperacao<EventoDasSimulado>.Sucesso(
                novo(TipoEventoDasSimulado.PagamentoConfirmado, guia.Id, null, null, guia.Valor, data));
        }, cancelamento);
    }

    private async Task<ResultadoOperacao<CompetenciaDasSimuladaDto>> OperarAsync(
        Guid empresaId,
        Guid? usuarioId,
        DateOnly mes,
        DecidirEvento decidir,
        CancellationToken cancelamento)
    {
        var empresa = await cadastro.BuscarEmpresaAsync(empresaId, RegimeFiscal.Mei, cancelamento);
        if (empresa is null)
        {
            return ResultadoOperacao<CompetenciaDasSimuladaDto>.Erro(
                FalhaOperacao.NaoEncontrado, "Empresa não encontrada.");
        }

        var agora = relogio.GetUtcNow();
        var hoje = ServicoDasMei.DataEmBrasilia(agora);
        if (mes.Day != 1 || mes < InicioDoMes(empresa.DataAbertura) || mes >= InicioDoMes(hoje)
            || (usuarioId is null && mes != CompetenciaAnterior(hoje)))
        {
            return ResultadoOperacao<CompetenciaDasSimuladaDto>.Erro(
                FalhaOperacao.Invalido, "Selecione uma competência concluída a partir da abertura da empresa.");
        }

        var eventos = await repositorio.ListarEventosAsync(empresaId, mes, mes.AddMonths(1), cancelamento);
        var revisao = (eventos.LastOrDefault()?.Revisao ?? 0) + 1;
        var decisao = decidir(CriarEvento, eventos, hoje);
        if (decisao.Valor is not { } escolhido)
        {
            return ResultadoOperacao<CompetenciaDasSimuladaDto>.Erro(decisao.Falha, decisao.Mensagem!);
        }

        if (escolhido.Revisao == revisao)
        {
            repositorio.Adicionar(escolhido);
            if (!await unidade.SalvarAsync(cancelamento))
            {
                return ResultadoOperacao<CompetenciaDasSimuladaDto>.Erro(
                    FalhaOperacao.Conflito, "A competência mudou. Atualize o painel para continuar.");
            }

            eventos = [.. eventos, escolhido];
        }

        return ResultadoOperacao<CompetenciaDasSimuladaDto>.Sucesso(Descrever(mes, hoje, eventos));

        EventoDasSimulado CriarEvento(
            TipoEventoDasSimulado tipo,
            Guid? guiaId,
            DateOnly? vencimento,
            DateOnly? limite,
            decimal? valor,
            DateOnly? dataPagamento)
        {
            return new()
            {
                Id = Guid.NewGuid(),
                EmpresaId = empresaId,
                MesReferencia = mes,
                Revisao = revisao,
                Tipo = tipo,
                UsuarioId = usuarioId,
                OcorridoEm = agora,
                GuiaId = guiaId,
                Vencimento = vencimento,
                LimiteAcolhimento = limite,
                Valor = valor,
                DataPagamento = dataPagamento
            };
        }
    }

    private CompetenciaDasSimuladaDto Descrever(
        DateOnly mes, DateOnly hoje, IReadOnlyList<EventoDasSimulado> eventos)
    {
        var guias = eventos.Where(evento => evento.Tipo == TipoEventoDasSimulado.GuiaEmitida)
            .Reverse()
            .Select(guia => new GuiaDasSimuladaDto(
                guia.Id, guia.Valor!.Value, guia.Vencimento!.Value, guia.LimiteAcolhimento!.Value,
                guia.UsuarioId is null))
            .ToArray();
        var ultimaConsulta = eventos.LastOrDefault(evento => evento.Tipo
            is TipoEventoDasSimulado.PagamentoNaoLocalizado or TipoEventoDasSimulado.PagamentoConfirmado);
        var banco = eventos.LastOrDefault(evento => evento.Tipo == TipoEventoDasSimulado.PagamentoNoBanco);
        var verificacao = ultimaConsulta?.Tipo switch
        {
            TipoEventoDasSimulado.PagamentoConfirmado => SituacaoVerificacaoDasSimulada.Confirmado,
            TipoEventoDasSimulado.PagamentoNaoLocalizado => SituacaoVerificacaoDasSimulada.NaoLocalizado,
            _ => SituacaoVerificacaoDasSimulada.NaoSolicitada
        };
        var pago = verificacao == SituacaoVerificacaoDasSimulada.Confirmado
            ? ultimaConsulta?.DataPagamento ?? (banco is null ? null : ServicoDasMei.DataEmBrasilia(banco.OcorridoEm))
            : null;
        var avaliacao = regras.AvaliarDas(mes, hoje, guias.FirstOrDefault()?.Vencimento, pago);
        return new(mes, hoje, avaliacao.Situacao, verificacao, ultimaConsulta?.OcorridoEm, pago, banco is not null, guias);
    }

    private DateOnly VencimentoSimulado(DateOnly mes, DateOnly hoje)
    {
        var vencimento = regras.AvaliarDas(mes, hoje, null, null).VencimentoNominal;
        while (vencimento.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            vencimento = vencimento.AddDays(1);
        }

        return vencimento;
    }

    private static DateOnly InicioDoMes(DateOnly data) => new(data.Year, data.Month, 1);

    private static DateOnly CompetenciaAnterior(DateOnly data) => InicioDoMes(data).AddMonths(-1);

    private static ResultadoOperacao<EventoDasSimulado> Conflito(string mensagem) =>
        ResultadoOperacao<EventoDasSimulado>.Erro(FalhaOperacao.Conflito, mensagem);

    private delegate EventoDasSimulado CriarEventoDas(
        TipoEventoDasSimulado tipo,
        Guid? guiaId,
        DateOnly? vencimento,
        DateOnly? limite,
        decimal? valor,
        DateOnly? dataPagamento = null);

    private delegate ResultadoOperacao<EventoDasSimulado> DecidirEvento(
        CriarEventoDas novo, IReadOnlyList<EventoDasSimulado> eventos, DateOnly hoje);
}
