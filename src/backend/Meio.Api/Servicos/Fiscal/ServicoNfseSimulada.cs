using System.Text.Json;
using Meio.Api.Servicos.Entrada;
using Meio.Application.Interfaces.Persistencia;
using Meio.Application.Validacoes.Mei;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Fiscal;

internal sealed class ServicoNfseSimulada(
    ContextoBancoMeio banco,
    IUnidadeDeTrabalho unidade,
    IRepositorioCadastro cadastro,
    ServicoAtivacaoMei ativacao,
    EmissorNfseSimulado emissor,
    RegrasFiscais fiscais,
    ServicoAvisosMei avisos,
    ServicoProcuracoesMei procuracoes,
    ServicoReceitasMei receitas,
    TimeProvider relogio)
{
    private static readonly TimeZoneInfo FusoBrasil = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public DateOnly Hoje => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(relogio.GetUtcNow(), FusoBrasil).DateTime);

    public async Task<IResult> ConfirmarNotaAsync(Guid empresaId, Guid usuarioId, Guid id, CancellationToken ct)
    {
        var pedido = await BuscarPedidoAsync(empresaId, id, ct);
        if (pedido is null)
        {
            return TypedResults.NotFound();
        }

        if (pedido.Simulada && pedido.Situacao is SituacaoPedidoNotaFiscal.NaFila or SituacaoPedidoNotaFiscal.Autorizado)
        {
            return Aceito(pedido);
        }

        if (!PodeConfirmar(pedido) || pedido.DataPrestacao > Hoje)
        {
            return Erro("Revise os dados da nota antes de confirmar o envio.", 409);
        }

        if (pedido.AgendamentoNotaFiscalId is { } agendaId)
        {
            var agenda = await BuscarAgendaAsync(empresaId, agendaId, ct);
            if (agenda is null || agenda.PausadoEm is not null || agenda.ReautorizacaoPendente)
            {
                return Erro("Autorize e retome o agendamento antes de confirmar a nota retida.", 409);
            }

            agenda.AtualizarRevisao();
        }

        pedido.Simulada = true;
        pedido.EnvioSimuladoConfirmado = true;
        pedido.Situacao = SituacaoPedidoNotaFiscal.NaFila;
        Auditar(empresaId, usuarioId, id, "confirmar-simulacao");
        if (await unidade.SalvarAsync(ct))
        {
            return Aceito(pedido);
        }

        var atual = await BuscarPedidoAsync(empresaId, id, ct);
        return atual is { Simulada: true, Situacao: SituacaoPedidoNotaFiscal.NaFila or SituacaoPedidoNotaFiscal.Autorizado }
            ? Aceito(atual)
            : Erro("A situação da nota mudou. Consulte novamente.", 409);
    }

    private static bool PodeConfirmar(PedidoNotaFiscal pedido) =>
        pedido.Situacao == SituacaoPedidoNotaFiscal.Rascunho
        || pedido.Simulada && (pedido.Situacao == SituacaoPedidoNotaFiscal.AguardandoAutorizacao
            || pedido.Situacao == SituacaoPedidoNotaFiscal.RevisarPrestacao && pedido.DataPrestacaoCorrigida);

    public async Task<IResult> CorrigirPrestacaoAsync(
        Guid empresaId, Guid usuarioId, Guid id, DateOnly data, CancellationToken ct)
    {
        if (data == default || data > Hoje)
        {
            return Erro("Informe uma data de prestação até hoje.", 400);
        }

        var pedido = await BuscarPedidoAsync(empresaId, id, ct);
        if (pedido is not { Simulada: true })
        {
            return TypedResults.NotFound();
        }

        if (pedido.Situacao is not (SituacaoPedidoNotaFiscal.RevisarPrestacao
            or SituacaoPedidoNotaFiscal.AguardandoAutorizacao))
        {
            return Erro("A ocorrência não está em revisão.", 409);
        }

        if (await banco.Set<DeclaracaoAnual>().AnyAsync(item => item.EmpresaId == empresaId
                && item.AnoReferencia == data.Year && item.TransmitidaEm != null, ct))
        {
            return Erro($"A declaração anual de {data.Year} já foi entregue. Abra um chamado para a equipe do Meio.",
                409);
        }

        pedido.DataPrestacao = data;
        pedido.DataPrestacaoCorrigida = true;
        Auditar(empresaId, usuarioId, id, "corrigir-data-simulacao");
        return await unidade.SalvarAsync(ct)
            ? TypedResults.NoContent()
            : Erro("A situação da nota mudou. Consulte novamente.", 409);
    }

    public async Task<IResult> GravarAgendaAsync(
        Guid empresaId, Guid usuarioId, Guid id, DadosAgendaSimulada dados, bool editar, CancellationToken ct)
    {
        if (!DadosValidos(dados) || id == Guid.Empty)
        {
            return Erro("Confira os dados do agendamento e a regra da data da prestação.", 400);
        }

        var agenda = await BuscarAgendaAsync(empresaId, id, ct);
        if (editar && agenda is null)
        {
            return TypedResults.NotFound();
        }

        if (!editar && agenda is not null)
        {
            return Equivalente(agenda, dados) && agenda.DiaDoMes == dados.DiaDoMes && agenda.InicioSimulacao.HasValue
                ? TypedResults.Ok(new
                {
                    agenda.Id
                })
                : Erro("O identificador pertence a outro agendamento.", 409);
        }

        if (editar && agenda!.Revisao != dados.Revisao)
        {
            return Erro("O agendamento mudou. Consulte novamente antes de editar.", 409);
        }

        var mesmosDados = agenda is not null && Equivalente(agenda, dados) && agenda.DadosFiscaisSimulacao is not null;
        var registro = mesmosDados ? agenda!.DadosFiscaisSimulacao : await CriarRetratoFiscalAsync(empresaId, dados, ct);
        if (registro is null)
        {
            return Erro("Tomador ou serviço indisponível.", 404);
        }

        var nova = agenda is null;
        var existenteLegado = agenda is { InicioSimulacao: null };
        agenda ??= new AgendamentoNotaFiscal
        {
            Id = id,
            EmpresaId = empresaId,
            TomadorId = dados.TomadorId,
            ServicoPrestadoId = dados.ServicoPrestadoId,
            Valor = dados.Valor,
            AutorizadoPorUsuarioId = usuarioId,
            AutorizadoEm = relogio.GetUtcNow()
        };

        if (!nova && !mesmosDados)
        {
            agenda.ReautorizacaoPendente = true;
            await ReterPendentesAsync(agenda, ct);
        }

        agenda.InicioSimulacao ??= Hoje;
        agenda.TomadorId = dados.TomadorId;
        agenda.ServicoPrestadoId = dados.ServicoPrestadoId;
        agenda.Valor = dados.Valor;
        agenda.DiaDoMes = dados.DiaDoMes;
        agenda.RegraPrestacao = dados.RegraPrestacao;
        agenda.DiaPrestacao = dados.DiaPrestacao;
        agenda.DadosFiscaisSimulacao = registro;
        agenda.AtualizarRevisao();

        if (nova)
        {
            banco.Add(agenda);
        }

        Auditar(empresaId, usuarioId, id, nova ? "agendar-simulacao" : "editar-agendamento-simulado", true);
        if (!await unidade.SalvarAsync(ct))
        {
            return Erro("O agendamento mudou. Consulte novamente.", 409);
        }

        return nova || existenteLegado
            ? TypedResults.Created($"/api/mei/empresas/{empresaId}/agendamentos-nota/{id}", new
            {
                agenda.Id
            })
            : TypedResults.Ok(new
            {
                agenda.Id,
                agenda.ReautorizacaoPendente
            });
    }

    public async Task<IResult> ReautorizarAsync(Guid empresaId, Guid usuarioId, Guid id, Guid revisao, CancellationToken ct)
    {
        var agenda = await BuscarAgendaAsync(empresaId, id, ct);
        if (agenda?.InicioSimulacao is null)
        {
            return TypedResults.NotFound();
        }

        if (agenda.Revisao != revisao)
        {
            return Erro("O agendamento mudou. Consulte novamente antes de autorizar.", 409);
        }

        agenda.ReautorizacaoPendente = false;
        agenda.AutorizadoPorUsuarioId = usuarioId;
        agenda.AutorizadoEm = relogio.GetUtcNow();
        agenda.AtualizarRevisao();
        Auditar(empresaId, usuarioId, id, "reautorizar-agendamento-simulado", true);
        return await unidade.SalvarAsync(ct)
            ? TypedResults.NoContent()
            : Erro("O agendamento mudou. Consulte novamente.", 409);
    }

    public async Task<IResult> SimularProximaAsync(Guid empresaId, Guid id, CancellationToken ct)
    {
        var agenda = await BuscarAgendaAsync(empresaId, id, ct);
        if (agenda?.InicioSimulacao is null)
        {
            return TypedResults.NotFound();
        }

        var data = DataProgramada(Hoje, agenda.DiaDoMes);
        if (data < agenda.InicioSimulacao)
        {
            data = DataProgramada(Hoje.AddMonths(1), agenda.DiaDoMes);
        }

        var pedido = await RegistrarOcorrenciaAsync(agenda, data, ct);
        return pedido is null
            ? Erro("O agendamento está pausado ou indisponível no momento.", 409)
            : Aceito(pedido);
    }

    public async Task ProcessarAsync(CancellationToken ct)
    {
        var hoje = Hoje;
        var inicioMes = new DateOnly(hoje.Year, hoje.Month, 1);
        var ultimoDia = hoje.Day == DateTime.DaysInMonth(hoje.Year, hoje.Month);
        var pedidos = banco.Set<PedidoNotaFiscal>();
        var agendas = await banco.Set<AgendamentoNotaFiscal>().AsNoTracking()
            .Where(item => item.InicioSimulacao.HasValue && item.InicioSimulacao <= hoje && item.PausadoEm == null
                && (item.DiaDoMes <= hoje.Day || item.DiaDoMes == null && ultimoDia)
                && !pedidos.Any(pedido => pedido.EmpresaId == item.EmpresaId
                    && pedido.AgendamentoNotaFiscalId == item.Id && pedido.CompetenciaAgendamento == inicioMes))
            .Select(item => new { item.EmpresaId, item.Id })
            .ToListAsync(ct);

        foreach (var identificador in agendas)
        {
            var agenda = await BuscarAgendaAsync(identificador.EmpresaId, identificador.Id, ct);
            if (agenda is not null)
            {
                await RegistrarOcorrenciaAsync(agenda, hoje, ct);
            }

            banco.ChangeTracker.Clear();
        }

        await RevisarRetidasDeMesAnteriorAsync(inicioMes, ct);

        var naFila = await pedidos.AsNoTracking()
            .Where(item => item.Simulada && item.Situacao == SituacaoPedidoNotaFiscal.NaFila)
            .OrderBy(item => item.SolicitadoEm)
            .Select(item => new { item.EmpresaId, item.Id })
            .ToListAsync(ct);

        foreach (var identificador in naFila)
        {
            await ProcessarPedidoAsync(identificador.EmpresaId, identificador.Id, ct);
            banco.ChangeTracker.Clear();
        }
    }

    private async Task<PedidoNotaFiscal?> RegistrarOcorrenciaAsync(
        AgendamentoNotaFiscal agenda, DateOnly dataExecucao, CancellationToken ct)
    {
        var dataProgramada = DataProgramada(dataExecucao, agenda.DiaDoMes);
        if (agenda.PausadoEm is not null || agenda.InicioSimulacao > dataProgramada
            || agenda.DadosFiscaisSimulacao is null || agenda.RegraPrestacao is null)
        {
            return null;
        }

        var mes = new DateOnly(dataProgramada.Year, dataProgramada.Month, 1);
        var existente = await BuscarOcorrenciaAsync(agenda, mes, ct);
        if (existente is not null)
        {
            return existente.Simulada ? existente : null;
        }

        if (!await AtivoAsync(agenda, ct))
        {
            return null;
        }

        var prestacao = CalcularPrestacao(agenda, dataProgramada);
        var dados = JsonSerializer.Deserialize<DadosFiscais>(agenda.DadosFiscaisSimulacao)!;
        var pedido = new PedidoNotaFiscal
        {
            Id = Guid.NewGuid(),
            EmpresaId = agenda.EmpresaId,
            TomadorId = agenda.TomadorId,
            ServicoPrestadoId = agenda.ServicoPrestadoId,
            AgendamentoNotaFiscalId = agenda.Id,
            CompetenciaAgendamento = mes,
            ChaveIdempotencia = $"nfse-sim:{agenda.Id:N}:{mes:yyyyMM}",
            DocumentoTomadorNaEmissao = dados.Documento,
            NomeTomadorNaEmissao = dados.Tomador,
            DescricaoServicoNaEmissao = dados.Descricao,
            CodigoTributacaoNacional = dados.Tributacao,
            CodigoMunicipio = dados.Municipio,
            Valor = agenda.Valor,
            DataPrestacao = prestacao,
            Situacao = SituacaoOcorrencia(agenda.ReautorizacaoPendente, prestacao, dataProgramada, dataExecucao),
            SolicitadoEm = relogio.GetUtcNow(),
            Simulada = true
        };

        agenda.AtualizarRevisao();
        banco.Add(pedido);
        if (pedido.Situacao == SituacaoPedidoNotaFiscal.AguardandoAutorizacao)
        {
            await AvisarRetencaoAsync(pedido, ct);
        }

        return await unidade.SalvarAsync(ct) ? pedido : await BuscarOcorrenciaAsync(agenda, mes, ct);
    }

    private async Task ProcessarPedidoAsync(Guid empresaId, Guid id, CancellationToken ct)
    {
        var pedido = await BuscarPedidoAsync(empresaId, id, ct);
        if (pedido is not { Simulada: true, Situacao: SituacaoPedidoNotaFiscal.NaFila }
            || !await ativacao.AcessoAtivoAsync(empresaId, ct))
        {
            return;
        }

        if (pedido.AgendamentoNotaFiscalId is { } agendaId)
        {
            var agenda = await BuscarAgendaAsync(empresaId, agendaId, ct);
            if (agenda is null || agenda.PausadoEm is not null
                || !await cadastro.TemAcessoAsync(agenda.AutorizadoPorUsuarioId, empresaId, RegimeFiscal.Mei, ct))
            {
                return;
            }

            agenda.AtualizarRevisao();
            if (agenda.ReautorizacaoPendente || !pedido.EnvioSimuladoConfirmado && !DadosAindaAutorizados(agenda, pedido))
            {
                pedido.EnvioSimuladoConfirmado = false;
                pedido.Situacao = SituacaoPedidoNotaFiscal.AguardandoAutorizacao;
                await AvisarRetencaoAsync(pedido, ct);
                await unidade.SalvarAsync(ct);
                return;
            }
        }

        if (!await procuracoes.TemProcuracaoValidaAsync(empresaId, FinalidadeAutorizacaoFiscal.EmissaoNotaFiscal,
                Hoje, ct))
        {
            pedido.EnvioSimuladoConfirmado = false;
            pedido.Situacao = SituacaoPedidoNotaFiscal.AguardandoAutorizacao;
            await AvisarRetencaoAsync(pedido, ct, semProcuracao: true);
            await unidade.SalvarAsync(ct);
            return;
        }

        var agora = relogio.GetUtcNow();
        var nota = emissor.Autorizar(pedido, agora);
        var emissao = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nota.AutorizadaEm, FusoBrasil).DateTime);
        var competencia = fiscais.DefinirCompetenciaReceita(pedido.DataPrestacao, emissao);
        var lancamento = LancamentoReceita.DaNotaAutorizada(nota, pedido, competencia, emissao, agora);
        banco.Add(nota);
        banco.Add(lancamento);
        pedido.Situacao = SituacaoPedidoNotaFiscal.Autorizado;
        if (competencia.RequerRevisao)
        {
            await avisos.GarantirAsync(empresaId, CodigosAviso.NotaEmMesDiferente, lancamento.Id.ToString("N"),
                GravidadeAviso.Atencao, $"A nota de {pedido.NomeTomadorNaEmissao} foi emitida em "
                + $"{emissao:dd/MM/yyyy}, em mês diferente do serviço ({pedido.DataPrestacao:dd/MM/yyyy}). "
                + TextosAvisoMei.NotaEmMesDiferente, "receitas", ct, unicaVez: true);
        }

        await receitas.AvisarRetificacaoAsync(empresaId, [competencia.Data.Year], ct);
        await avisos.EncerrarAsync(empresaId, CodigosAviso.NotaRetida, pedido.Id.ToString("N"), ct);
        await unidade.SalvarAsync(ct);
    }

    /// <summary>
    /// Cancela a nota simulada, sem prazo, e estorna a receita no mês em que ela entrou (item 1.3). O cancelamento
    /// oficial depende das regras do emissor nacional, que serão fechadas na homologação.
    /// </summary>
    public async Task<IResult> CancelarNotaAsync(Guid empresaId, Guid usuarioId, Guid id, string? motivo,
        CancellationToken ct)
    {
        motivo = motivo?.Trim();
        if (string.IsNullOrEmpty(motivo) || motivo.Length > 500)
        {
            return Erro("Informe o motivo do cancelamento, com até 500 caracteres.", 400);
        }

        var pedido = await BuscarPedidoAsync(empresaId, id, ct);
        if (pedido is null)
        {
            return TypedResults.NotFound();
        }

        var nota = await banco.Set<NotaFiscal>()
            .SingleOrDefaultAsync(item => item.EmpresaId == empresaId && item.PedidoNotaFiscalId == id, ct);
        if (pedido.Situacao != SituacaoPedidoNotaFiscal.Autorizado || nota is null || nota.CanceladaEm is not null)
        {
            return Erro("Só é possível cancelar nota autorizada.", 409);
        }

        if (!nota.Simulada)
        {
            return Erro("O cancelamento de nota oficial depende da homologação do emissor nacional.", 409);
        }

        var agora = relogio.GetUtcNow();
        nota.CanceladaEm = agora;
        nota.MotivoCancelamento = motivo;
        nota.CanceladaPorUsuarioId = usuarioId;
        pedido.Situacao = SituacaoPedidoNotaFiscal.Cancelado;
        banco.Add(new EventoNotaFiscal
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            NotaFiscalId = nota.Id,
            Tipo = TipoEventoNotaFiscal.Cancelamento,
            RegistradoEm = agora,
            RegistradoNoEmissorEm = agora,
            Motivo = motivo
        });
        var lancamento = await banco.Set<LancamentoReceita>()
            .SingleOrDefaultAsync(item => item.EmpresaId == empresaId && item.NotaFiscalId == nota.Id, ct);
        if (lancamento is not null)
        {
            lancamento.EstornadoEm = agora;
            await receitas.AvisarRetificacaoAsync(empresaId, [lancamento.InicioPeriodo.Year], ct);
        }

        Auditar(empresaId, usuarioId, id, "cancelar-nota-simulada");
        return await unidade.SalvarAsync(ct)
            ? TypedResults.NoContent()
            : Erro("A situação da nota mudou. Consulte novamente.", 409);
    }

    /// <summary>
    /// Ocorrência agendada retida que não saiu até o último dia do mês vai para revisão, com o aviso de nota em mês
    /// diferente do serviço (item 1.1).
    /// </summary>
    private async Task RevisarRetidasDeMesAnteriorAsync(DateOnly inicioMes, CancellationToken ct)
    {
        var retidas = await banco.Set<PedidoNotaFiscal>().Where(item => item.Simulada
                && item.AgendamentoNotaFiscalId != null && item.CompetenciaAgendamento < inicioMes
                && item.Situacao == SituacaoPedidoNotaFiscal.AguardandoAutorizacao)
            .ToListAsync(ct);
        foreach (var pedido in retidas)
        {
            pedido.Situacao = SituacaoPedidoNotaFiscal.RevisarPrestacao;
            pedido.EnvioSimuladoConfirmado = false;
            await avisos.GarantirAsync(pedido.EmpresaId, CodigosAviso.NotaEmMesDiferente, pedido.Id.ToString("N"),
                GravidadeAviso.Atencao, $"A nota agendada para {pedido.NomeTomadorNaEmissao} não saiu no mês do "
                + "serviço e foi para revisão. Se for emitida agora, a receita conta na data do serviço e o "
                + "lançamento será revisado pela equipe.", "notas", ct, unicaVez: true);
        }

        if (retidas.Count > 0)
        {
            await unidade.SalvarAsync(ct);
            banco.ChangeTracker.Clear();
        }
    }

    private static bool DadosAindaAutorizados(AgendamentoNotaFiscal agenda, PedidoNotaFiscal pedido)
    {
        if (agenda.DadosFiscaisSimulacao is null)
        {
            return false;
        }

        var dados = JsonSerializer.Deserialize<DadosFiscais>(agenda.DadosFiscaisSimulacao);
        return dados is not null && agenda.TomadorId == pedido.TomadorId && agenda.ServicoPrestadoId == pedido.ServicoPrestadoId
            && agenda.Valor == pedido.Valor && dados.Documento == pedido.DocumentoTomadorNaEmissao
            && dados.Tomador == pedido.NomeTomadorNaEmissao && dados.Descricao == pedido.DescricaoServicoNaEmissao
            && dados.Tributacao == pedido.CodigoTributacaoNacional && dados.Municipio == pedido.CodigoMunicipio;
    }

    private async Task ReterPendentesAsync(AgendamentoNotaFiscal agenda, CancellationToken ct)
    {
        var pedidos = await banco.Set<PedidoNotaFiscal>().Where(item => item.EmpresaId == agenda.EmpresaId
            && item.AgendamentoNotaFiscalId == agenda.Id && item.Simulada
            && item.Situacao == SituacaoPedidoNotaFiscal.NaFila).ToListAsync(ct);
        foreach (var pedido in pedidos)
        {
            pedido.EnvioSimuladoConfirmado = false;
            pedido.Situacao = SituacaoPedidoNotaFiscal.AguardandoAutorizacao;
            await AvisarRetencaoAsync(pedido, ct);
        }
    }

    private async Task<bool> AtivoAsync(AgendamentoNotaFiscal agenda, CancellationToken ct) =>
        await ativacao.AcessoAtivoAsync(agenda.EmpresaId, ct)
        && await cadastro.TemAcessoAsync(agenda.AutorizadoPorUsuarioId, agenda.EmpresaId, RegimeFiscal.Mei, ct);

    private Task AvisarRetencaoAsync(PedidoNotaFiscal pedido, CancellationToken ct, bool semProcuracao = false) =>
        avisos.GarantirAsync(pedido.EmpresaId, CodigosAviso.NotaRetida, pedido.Id.ToString("N"),
            GravidadeAviso.Atencao, semProcuracao
                ? $"A nota de {pedido.NomeTomadorNaEmissao} foi retida porque não há procuração de NFS-e válida "
                    + "hoje. Fale com a equipe do Meio para registrar a procuração."
                : $"A nota de {pedido.NomeTomadorNaEmissao} foi retida. Reautorize o agendamento e revise a nota em "
                    + "Notas.", "notas", ct);

    private Task<AgendamentoNotaFiscal?> BuscarAgendaAsync(Guid empresaId, Guid id, CancellationToken ct) =>
        banco.Set<AgendamentoNotaFiscal>().SingleOrDefaultAsync(item => item.EmpresaId == empresaId && item.Id == id, ct);

    private Task<PedidoNotaFiscal?> BuscarOcorrenciaAsync(
        AgendamentoNotaFiscal agenda, DateOnly mes, CancellationToken ct) =>
        banco.Set<PedidoNotaFiscal>().AsNoTracking().FirstOrDefaultAsync(item =>
            item.AgendamentoNotaFiscalId == agenda.Id && item.EmpresaId == agenda.EmpresaId
                && item.CompetenciaAgendamento == mes, ct);

    private Task<PedidoNotaFiscal?> BuscarPedidoAsync(Guid empresaId, Guid id, CancellationToken ct) =>
        banco.Set<PedidoNotaFiscal>().SingleOrDefaultAsync(item => item.EmpresaId == empresaId && item.Id == id, ct);

    private async Task<string?> CriarRetratoFiscalAsync(Guid empresaId, DadosAgendaSimulada dados, CancellationToken ct)
    {
        var tomador = await banco.Set<Tomador>().AsNoTracking().SingleOrDefaultAsync(item =>
            item.EmpresaId == empresaId && item.Id == dados.TomadorId && item.ArquivadoEm == null, ct);
        var servico = await banco.Set<ServicoPrestado>().AsNoTracking().SingleOrDefaultAsync(item =>
            item.EmpresaId == empresaId && item.Id == dados.ServicoPrestadoId && item.ArquivadoEm == null, ct);
        return tomador is null || servico is null
            ? null
            : JsonSerializer.Serialize(new DadosFiscais(tomador.Cnpj, tomador.Nome, servico.Descricao ?? servico.Nome,
                servico.CodigoTributacaoNacional, servico.CodigoMunicipio));
    }

    private void Auditar(Guid empresaId, Guid usuarioId, Guid id, string acao, bool agenda = false) =>
        unidade.RegistrarAuditoria(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = empresaId,
            RegistroId = id,
            Acao = acao,
            TipoRegistro = agenda ? nameof(AgendamentoNotaFiscal) : nameof(PedidoNotaFiscal),
            Resultado = "simulado",
            OcorridoEm = relogio.GetUtcNow()
        });

    private static bool DadosValidos(DadosAgendaSimulada dados) =>
        ValidadorNotaMei.ValorValido(dados.Valor) && ValidadorNotaMei.DiaAgendamentoValido(dados.DiaDoMes)
        && Enum.IsDefined(dados.RegraPrestacao)
        && (dados.RegraPrestacao == ProgramacaoPrestacao.DiaFixo
            ? dados.DiaPrestacao is >= 1 and <= 28
            : dados.DiaPrestacao is null);

    private static bool Equivalente(AgendamentoNotaFiscal agenda, DadosAgendaSimulada dados) =>
        agenda.TomadorId == dados.TomadorId && agenda.ServicoPrestadoId == dados.ServicoPrestadoId
        && agenda.Valor == dados.Valor && agenda.RegraPrestacao == dados.RegraPrestacao
        && agenda.DiaPrestacao == dados.DiaPrestacao;

    private static DateOnly CalcularPrestacao(AgendamentoNotaFiscal agenda, DateOnly dataProgramada) =>
        agenda.RegraPrestacao switch
        {
            ProgramacaoPrestacao.DiaFixo => new(dataProgramada.Year, dataProgramada.Month, agenda.DiaPrestacao!.Value),
            ProgramacaoPrestacao.UltimoDia => DataProgramada(dataProgramada, null),
            _ => dataProgramada
        };

    internal static DateOnly DataProgramada(DateOnly mes, int? dia) =>
        new(mes.Year, mes.Month, dia ?? DateTime.DaysInMonth(mes.Year, mes.Month));

    internal static SituacaoPedidoNotaFiscal SituacaoOcorrencia(
        bool reautorizacaoPendente, DateOnly prestacao, DateOnly programada, DateOnly execucao) =>
        reautorizacaoPendente ? SituacaoPedidoNotaFiscal.AguardandoAutorizacao
            : prestacao > execucao || programada != execucao ? SituacaoPedidoNotaFiscal.RevisarPrestacao
            : SituacaoPedidoNotaFiscal.NaFila;

    private static IResult Aceito(PedidoNotaFiscal pedido) =>
        TypedResults.Accepted($"/api/mei/empresas/{pedido.EmpresaId}/pedidos-nota/{pedido.Id}",
            new PedidoSimuladoRecebido(pedido.Id, pedido.Situacao));

    private static IResult Erro(string detalhe, int status) => TypedResults.Problem(detalhe, statusCode: status);

    private sealed record DadosFiscais(string Documento, string Tomador, string Descricao, string Tributacao, string Municipio);
}

/// <summary>Dados autorizados e regra da prestação para simular a recorrência.</summary>
internal sealed record DadosAgendaSimulada(
    Guid TomadorId, Guid ServicoPrestadoId, decimal Valor, int? DiaDoMes,
    ProgramacaoPrestacao RegraPrestacao, int? DiaPrestacao, Guid? Revisao = null);

/// <summary>Identifica a ocorrência simulada e seu estado atual.</summary>
internal sealed record PedidoSimuladoRecebido(Guid Id, SituacaoPedidoNotaFiscal Situacao);
