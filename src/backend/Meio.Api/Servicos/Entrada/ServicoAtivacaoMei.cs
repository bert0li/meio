using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Meio.Api.Configuracoes;
using Meio.Application.Dtos.Mei;
using Meio.Application.Servicos.Mei;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Meio.Api.Servicos.Entrada;

internal sealed class ServicoAtivacaoMei(
    ContextoBancoMeio banco, ClienteAsaas cliente, ServicoConvitesMei convites,
    IOptions<ConfiguracaoPlanoMensal> plano, IOptions<ConfiguracaoAsaas> asaas,
    TimeProvider relogio, ILogger<ServicoAtivacaoMei> registros)
{
    public async Task<AtivacaoMeiDto> ConsultarAsync(Guid empresaId, CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow();
        var ativo = await AcessoAtivoAsync(empresaId, cancelamento);
        var convite = await banco.Set<Convite>().Where(item => item.EmpresaId == empresaId
                && item.AceitoEm == null && item.RevogadoEm == null && (item.ExpiraEm == null || item.ExpiraEm > agora))
            .OrderByDescending(item => item.EmitidoEm).Select(item => (Guid?)item.Id)
            .FirstOrDefaultAsync(cancelamento);
        var checkout = await UltimoCheckoutAsync(empresaId, cancelamento);

        return new(ativo, convite, checkout?.Situacao, checkout is { Situacao: SituacaoCheckoutMensal.Pendente }
            ? checkout.Endereco : null, plano.Value.ValorMensal, asaas.Value.Habilitado);
    }

    public async Task<bool> AcessoAtivoAsync(Guid empresaId, CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow();
        return await banco.Set<Convite>().AnyAsync(item => item.EmpresaId == empresaId && item.AceitoEm != null
                && item.RevogadoEm == null && (item.ExpiraEm == null || item.ExpiraEm > agora), cancelamento)
            || await banco.Set<CheckoutMensalMei>().AnyAsync(
                item => item.EmpresaId == empresaId && item.Situacao == SituacaoCheckoutMensal.Pago, cancelamento);
    }

    public async Task<ResultadoOperacao<Convite>> AceitarConviteAsync(
        Guid empresaId, Guid usuarioId, Guid conviteId, CancellationToken cancelamento)
    {
        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        await BloquearEmpresaAsync(empresaId, cancelamento);
        var checkout = await UltimoCheckoutAsync(empresaId, cancelamento);
        if (checkout?.Situacao is SituacaoCheckoutMensal.Preparando or SituacaoCheckoutMensal.Pendente
            or SituacaoCheckoutMensal.Pago)
        {
            return ResultadoOperacao<Convite>.Erro(FalhaOperacao.Conflito,
                "Encerre o checkout em aberto antes de usar um convite.");
        }

        var resultado = await convites.AceitarAsync(empresaId, usuarioId, conviteId, cancelamento);
        await transacao.CommitAsync(cancelamento);
        return resultado;
    }

    public async Task<IResult> IniciarAsync(Guid empresaId, CancellationToken cancelamento)
    {
        if (!asaas.Value.Habilitado)
        {
            return TypedResults.Problem("O checkout ainda não está configurado neste ambiente.", statusCode: 503);
        }

        CheckoutMensalMei checkout;
        await using (var transacao = await banco.Database.BeginTransactionAsync(cancelamento))
        {
            await BloquearEmpresaAsync(empresaId, cancelamento);
            if (await AcessoAtivoAsync(empresaId, cancelamento))
            {
                return TypedResults.Problem("O acesso da empresa já está ativo.", statusCode: 409);
            }

            var anterior = await UltimoCheckoutAsync(empresaId, cancelamento);
            if (anterior?.Situacao is SituacaoCheckoutMensal.Preparando or SituacaoCheckoutMensal.Pendente)
            {
                return TypedResults.Ok(await ConsultarAsync(empresaId, cancelamento));
            }

            checkout = new CheckoutMensalMei
            {
                Id = Guid.NewGuid(),
                EmpresaId = empresaId,
                Valor = plano.Value.ValorMensal,
                Situacao = SituacaoCheckoutMensal.Preparando,
                CriadoEm = relogio.GetUtcNow()
            };
            banco.Add(checkout);
            await banco.SaveChangesAsync(cancelamento);
            await transacao.CommitAsync(cancelamento);
        }

        RespostaCheckoutAsaas? resposta;
        try
        {
            resposta = await cliente.CriarAsync(checkout, cancelamento);
        }
        catch (Exception erro) when (!cancelamento.IsCancellationRequested
            && erro is HttpRequestException or JsonException or OperationCanceledException or InvalidDataException)
        {
            registros.LogWarning("Checkout {CheckoutId} aguarda reconciliação com o Asaas.", checkout.Id);
            return TypedResults.Problem("Não foi possível confirmar a criação do checkout. Consulte a situação antes de tentar novamente.",
                statusCode: 503);
        }

        banco.Entry(checkout).State = EntityState.Detached;
        await using var finalizacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var atual = await BloquearCheckoutAsync(checkout.Id, cancelamento);
        if (resposta is not null)
        {
            atual.ReferenciaAsaas ??= resposta.Id;
            if (atual.ReferenciaAsaas != resposta.Id)
            {
                return TypedResults.Problem("A referência do checkout precisa ser reconciliada.", statusCode: 409);
            }

            atual.Endereco = cliente.ObterEndereco(resposta.Id, resposta.Endereco);
            if (atual.Situacao == SituacaoCheckoutMensal.Preparando)
            {
                atual.Situacao = SituacaoCheckoutMensal.Pendente;
            }
        }
        else if (atual.Situacao == SituacaoCheckoutMensal.Preparando)
        {
            atual.Situacao = SituacaoCheckoutMensal.Cancelado;
        }

        await banco.SaveChangesAsync(cancelamento);
        await finalizacao.CommitAsync(cancelamento);
        return resposta is not null
            ? TypedResults.Ok(await ConsultarAsync(empresaId, cancelamento))
            : TypedResults.Problem("O Asaas recusou a criação do checkout. Confira a configuração.", statusCode: 503);
    }

    public bool AutenticarWebhook(string token)
    {
        return asaas.Value.Habilitado && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(asaas.Value.TokenWebhook), Encoding.UTF8.GetBytes(token));
    }

    public async Task<IResult> ReceberAsync(NotificacaoAsaas aviso, CancellationToken cancelamento)
    {
        var transicao = (aviso.Evento, aviso.Checkout?.Situacao) switch
        {
            ("CHECKOUT_CREATED", "ACTIVE" or null) => SituacaoCheckoutMensal.Pendente,
            ("CHECKOUT_PAID", "PAID" or null) => SituacaoCheckoutMensal.Pago,
            ("CHECKOUT_CANCELED", "CANCELED" or null) => SituacaoCheckoutMensal.Cancelado,
            ("CHECKOUT_EXPIRED", "EXPIRED" or null) => SituacaoCheckoutMensal.Expirado,
            _ => (SituacaoCheckoutMensal?)null
        };

        if (transicao.HasValue && aviso.Checkout is { Id.Length: > 0 and <= 100 } notificacao)
        {
            return await RegistrarCheckoutAsync(notificacao, transicao.Value, cancelamento);
        }

        if (aviso.Evento is "PAYMENT_CONFIRMED" or "PAYMENT_RECEIVED"
            && aviso.Cobranca is { Checkout.Length: > 0, Assinatura.Length: > 0 and <= 255, Id.Length: > 0 and <= 255 })
        {
            return await RegistrarCobrancaAsync(aviso.Cobranca, cancelamento);
        }

        return TypedResults.NoContent();
    }

    private async Task<IResult> RegistrarCheckoutAsync(
        CheckoutNotificadoAsaas notificacao, SituacaoCheckoutMensal situacao, CancellationToken cancelamento)
    {
        var id = Guid.TryParse(notificacao.ReferenciaExterna, out var local)
            ? local
            : await banco.Set<CheckoutMensalMei>().Where(item => item.ReferenciaAsaas == notificacao.Id)
                .Select(item => item.Id).FirstOrDefaultAsync(cancelamento);
        if (id == Guid.Empty || !await banco.Set<CheckoutMensalMei>().AnyAsync(item => item.Id == id, cancelamento))
        {
            return TypedResults.NoContent();
        }

        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var checkout = await BloquearCheckoutAsync(id, cancelamento);
        if (checkout.ReferenciaAsaas is not null && checkout.ReferenciaAsaas != notificacao.Id)
        {
            return TypedResults.Problem("Checkout não corresponde à referência registrada.", statusCode: 409);
        }

        checkout.ReferenciaAsaas ??= notificacao.Id!;
        if (situacao == SituacaoCheckoutMensal.Pago || checkout.Situacao == SituacaoCheckoutMensal.Preparando
            || checkout.Situacao == SituacaoCheckoutMensal.Pendente && situacao != SituacaoCheckoutMensal.Pendente)
        {
            checkout.Situacao = situacao;
        }

        if (checkout.Situacao == SituacaoCheckoutMensal.Pendente)
        {
            checkout.Endereco ??= cliente.ObterEndereco(checkout.ReferenciaAsaas, null);
        }

        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return TypedResults.NoContent();
    }

    private async Task<IResult> RegistrarCobrancaAsync(CobrancaNotificadaAsaas cobranca, CancellationToken cancelamento)
    {
        var id = await banco.Set<CheckoutMensalMei>().Where(item => item.ReferenciaAsaas == cobranca.Checkout)
            .Select(item => item.Id).FirstOrDefaultAsync(cancelamento);
        if (id == Guid.Empty)
        {
            return TypedResults.NoContent();
        }

        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var checkout = await BloquearCheckoutAsync(id, cancelamento);
        if (cobranca.Valor != checkout.Valor || cobranca.Vencimento is not { } vencimento)
        {
            return TypedResults.Problem("Cobrança não corresponde às condições do checkout.", statusCode: 409);
        }

        var assinatura = await banco.Set<Assinatura>()
            .SingleOrDefaultAsync(item => item.ReferenciaProvedor == cobranca.Assinatura, cancelamento);
        if (assinatura is not null && assinatura.EmpresaId != checkout.EmpresaId)
        {
            return TypedResults.Problem("A assinatura pertence a outra empresa.", statusCode: 409);
        }

        var agora = relogio.GetUtcNow();
        if (assinatura is null)
        {
            assinatura = new Assinatura
            {
                Id = Guid.NewGuid(),
                EmpresaId = checkout.EmpresaId,
                ReferenciaProvedor = cobranca.Assinatura!,
                CriadaEm = checkout.CriadoEm,
                AtivadaEm = agora
            };
            banco.Add(assinatura);
        }

        if (!await banco.Set<CobrancaAssinatura>()
            .AnyAsync(item => item.ReferenciaProvedor == cobranca.Id, cancelamento))
        {
            banco.Add(new CobrancaAssinatura
            {
                Id = Guid.NewGuid(),
                EmpresaId = checkout.EmpresaId,
                AssinaturaId = assinatura.Id,
                ReferenciaProvedor = cobranca.Id!,
                Valor = cobranca.Valor,
                Vencimento = vencimento,
                SituacaoPagamento = SituacaoPagamentoAssinatura.Confirmado,
                PagamentoConfirmadoEm = agora
            });
        }

        checkout.Situacao = SituacaoCheckoutMensal.Pago;
        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return TypedResults.NoContent();
    }

    private Task<CheckoutMensalMei?> UltimoCheckoutAsync(Guid empresaId, CancellationToken cancelamento)
    {
        return banco.Set<CheckoutMensalMei>().AsNoTracking().Where(item => item.EmpresaId == empresaId)
            .OrderByDescending(item => item.CriadoEm).ThenByDescending(item => item.Id).FirstOrDefaultAsync(cancelamento);
    }

    private async Task BloquearEmpresaAsync(Guid empresaId, CancellationToken cancelamento)
    {
        await banco.Set<Empresa>().FromSqlInterpolated($"SELECT * FROM empresas WHERE Id = {empresaId} FOR UPDATE")
            .AsNoTracking().ToListAsync(cancelamento);
    }

    private async Task<CheckoutMensalMei> BloquearCheckoutAsync(Guid id, CancellationToken cancelamento)
    {
        var itens = await banco.Set<CheckoutMensalMei>().FromSqlInterpolated(
            $"SELECT * FROM checkouts_mensais_mei WHERE Id = {id} FOR UPDATE").ToListAsync(cancelamento);
        return itens.Single();
    }
}
