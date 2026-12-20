using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Entrada;

/// <summary>Dados da procuração conferida pelo operador até existir a conferência oficial.</summary>
internal sealed record RegistroProcuracaoMei(FinalidadeAutorizacaoFiscal Finalidade, DateOnly ConfirmadaEm,
    DateOnly? ValidaAte, string Referencia);

/// <summary>Registro e revogação de procurações na ficha do cliente (item 3.3 do documento de ajustes).</summary>
internal sealed class ServicoProcuracoesMei(
    ContextoBancoMeio banco, IUnidadeDeTrabalho unidade, ServicoAvisosMei avisos, TimeProvider relogio)
{
    private static readonly TimeSpan Brasilia = TimeSpan.FromHours(-3);

    /// <summary>Procuração não revogada, confirmada até a data e sem validade vencida.</summary>
    public static bool ValidaEm(AutorizacaoFiscal procuracao, DateOnly data) =>
        procuracao.RevogadaEm is null
        && DateOnly.FromDateTime(procuracao.ConfirmadaEm.ToOffset(Brasilia).DateTime) <= data
        && (procuracao.ValidaAte is null || procuracao.ValidaAte >= data);

    public async Task<bool> TemProcuracaoValidaAsync(Guid empresaId, FinalidadeAutorizacaoFiscal finalidade,
        DateOnly data, CancellationToken cancelamento)
    {
        var procuracoes = await banco.Set<AutorizacaoFiscal>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId && item.Finalidade == finalidade && item.RevogadaEm == null)
            .ToListAsync(cancelamento);
        return procuracoes.Any(item => ValidaEm(item, data));
    }

    public async Task<IResult> RegistrarAsync(Guid empresaId, Guid operadorId, RegistroProcuracaoMei dados,
        CancellationToken cancelamento)
    {
        var referencia = dados.Referencia?.Trim();
        var hoje = DateOnly.FromDateTime(relogio.GetUtcNow().ToOffset(Brasilia).DateTime);
        if (!Enum.IsDefined(dados.Finalidade) || string.IsNullOrEmpty(referencia) || referencia.Length > 255
            || dados.ConfirmadaEm == default || dados.ConfirmadaEm > hoje
            || dados.ValidaAte is { } validade && validade < dados.ConfirmadaEm)
        {
            return TypedResults.Problem("Informe a finalidade, a data de confirmação até hoje, a validade e a "
                + "referência da procuração.", statusCode: 400);
        }

        if (!await banco.Set<Empresa>().AnyAsync(item => item.Id == empresaId, cancelamento))
        {
            return TypedResults.NotFound();
        }

        var procuracao = new AutorizacaoFiscal
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            Finalidade = dados.Finalidade,
            ReferenciaOficial = referencia,
            ConfirmadaEm = new DateTimeOffset(dados.ConfirmadaEm.ToDateTime(TimeOnly.MinValue), Brasilia),
            ValidaAte = dados.ValidaAte
        };
        banco.Add(procuracao);
        if (ValidaEm(procuracao, hoje))
        {
            await avisos.EncerrarAsync(empresaId, CodigosAviso.ProcuracaoInvalida, dados.Finalidade.ToString(),
                cancelamento);
            await avisos.EncerrarAsync(empresaId, CodigosAviso.ProcuracaoPertoDoVencimento,
                dados.Finalidade.ToString(), cancelamento);
        }

        Auditar(empresaId, operadorId, procuracao.Id, "registrar-procuracao");
        await unidade.SalvarAsync(cancelamento);
        return TypedResults.Created($"/api/operacao/mei/clientes/{empresaId}/procuracoes/{procuracao.Id}",
            new
            {
                procuracao.Id
            });
    }

    public async Task<IResult> RevogarAsync(Guid empresaId, Guid id, Guid operadorId, CancellationToken cancelamento)
    {
        var procuracao = await banco.Set<AutorizacaoFiscal>()
            .SingleOrDefaultAsync(item => item.EmpresaId == empresaId && item.Id == id, cancelamento);
        if (procuracao is null)
        {
            return TypedResults.NotFound();
        }

        if (procuracao.RevogadaEm is not null)
        {
            return TypedResults.NoContent();
        }

        procuracao.RevogadaEm = relogio.GetUtcNow();
        Auditar(empresaId, operadorId, id, "revogar-procuracao");
        await unidade.SalvarAsync(cancelamento);
        return TypedResults.NoContent();
    }

    private void Auditar(Guid empresaId, Guid usuarioId, Guid id, string acao) =>
        unidade.RegistrarAuditoria(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = empresaId,
            RegistroId = id,
            Acao = acao,
            TipoRegistro = nameof(AutorizacaoFiscal),
            Resultado = "registrado",
            OcorridoEm = relogio.GetUtcNow()
        });
}
