using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;

namespace Meio.Application.Servicos.Mei;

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
