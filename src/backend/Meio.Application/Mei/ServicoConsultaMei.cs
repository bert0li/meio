using Meio.Application.Persistencia;
using Meio.Domain.Entidade;

namespace Meio.Application.Mei;

public sealed class ServicoConsultaMei<TEntidade>(IRepositorioDaEmpresa<TEntidade> repositorio)
    where TEntidade : class, IEntidadeDaEmpresa
{
    public Task<IReadOnlyList<TEntidade>> ListarAsync(
        Guid empresaId,
        int pagina,
        int tamanho,
        CancellationToken cancelamento)
    {
        return repositorio.ListarAsync(empresaId, pagina, tamanho, cancelamento);
    }

    public Task<TEntidade?> BuscarAsync(Guid empresaId, Guid id, CancellationToken cancelamento)
    {
        return repositorio.BuscarAsync(empresaId, id, cancelamento);
    }
}
