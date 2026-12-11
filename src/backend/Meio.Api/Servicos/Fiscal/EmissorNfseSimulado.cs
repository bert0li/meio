using Meio.Domain.Entidade;

namespace Meio.Api.Servicos.Fiscal;

internal sealed class EmissorNfseSimulado
{
    public NotaFiscal Autorizar(PedidoNotaFiscal pedido, DateTimeOffset agora) => new()
    {
        Id = Guid.NewGuid(),
        EmpresaId = pedido.EmpresaId,
        PedidoNotaFiscalId = pedido.Id,
        Numero = $"SIM-{pedido.Id:N}",
        ChaveAcesso = $"SIMULADA-{pedido.Id:N}",
        AutorizadaEm = agora,
        Simulada = true
    };
}
