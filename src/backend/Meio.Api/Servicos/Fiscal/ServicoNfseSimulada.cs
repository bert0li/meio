using System.Text.Json;
using Meio.Api.Servicos.Entrada;
using Meio.Application.Interfaces.Persistencia;
using Meio.Application.Validacoes.Mei;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Fiscal;

internal sealed class ServicoNfseSimulada(
    ContextoBancoMeio banco,
    IUnidadeDeTrabalho unidade,
    IRepositorioCadastro cadastro,
    ServicoAtivacaoMei ativacao,
    EmissorNfseSimulado emissor,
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
            AvisarAutorizacao(pedido.EmpresaId);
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
                AvisarAutorizacao(empresaId);
                await unidade.SalvarAsync(ct);
                return;
            }
        }

        var agora = relogio.GetUtcNow();
        var nota = emissor.Autorizar(pedido, agora);
        banco.Add(nota);
        banco.Add(LancamentoReceita.DaNotaAutorizada(nota, pedido, agora));
        pedido.Situacao = SituacaoPedidoNotaFiscal.Autorizado;
        await unidade.SalvarAsync(ct);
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
            AvisarAutorizacao(pedido.EmpresaId);
        }
    }

    private async Task<bool> AtivoAsync(AgendamentoNotaFiscal agenda, CancellationToken ct) =>
        await ativacao.AcessoAtivoAsync(agenda.EmpresaId, ct)
        && await cadastro.TemAcessoAsync(agenda.AutorizadoPorUsuarioId, agenda.EmpresaId, RegimeFiscal.Mei, ct);

    private void AvisarAutorizacao(Guid empresaId) => banco.Add(new Aviso
    {
        Id = Guid.NewGuid(),
        EmpresaId = empresaId,
        Codigo = "nfse-simulada-aguardando-autorizacao",
        Mensagem = "Uma nota simulada foi retida. Reautorize o agendamento e revise a nota em Notas.",
        GeradoEm = relogio.GetUtcNow()
    });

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
