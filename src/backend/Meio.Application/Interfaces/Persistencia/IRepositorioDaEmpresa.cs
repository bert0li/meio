using System.Linq.Expressions;
using Meio.Domain.Entidade;

namespace Meio.Application.Interfaces.Persistencia;

public interface IRepositorioDaEmpresa<TEntidade> where TEntidade : class, IEntidadeDaEmpresa
{
    Task<TEntidade?> BuscarParaAlterarAsync(Guid empresaId, Guid id, CancellationToken cancelamento);

    Task<TEntidade?> BuscarAsync(Guid empresaId, Guid id, CancellationToken cancelamento);

    Task<TEntidade?> BuscarPrimeiroAsync(
        Guid empresaId,
        Expression<Func<TEntidade, bool>> criterio,
        CancellationToken cancelamento);

    Task<TEntidade?> BuscarMaisRecenteAsync<TChave>(
        Guid empresaId,
        Expression<Func<TEntidade, bool>> criterio,
        Expression<Func<TEntidade, TChave>> ordenarPor,
        CancellationToken cancelamento);

    Task<IReadOnlyList<TEntidade>> ListarAsync(
        Guid empresaId,
        int pagina,
        int tamanho,
        CancellationToken cancelamento);

    void Adicionar(TEntidade entidade);
}
