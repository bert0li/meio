using System.Linq.Expressions;
using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Repositorios;

public sealed class RepositorioDaEmpresa<TEntidade>(ContextoBancoMeio contexto)
    : IRepositorioDaEmpresa<TEntidade>
    where TEntidade : class, IEntidadeDaEmpresa
{
    public Task<TEntidade?> BuscarParaAlterarAsync(
        Guid empresaId,
        Guid id,
        CancellationToken cancelamento)
    {
        return contexto.Set<TEntidade>().SingleOrDefaultAsync(
            entidade => entidade.EmpresaId == empresaId && entidade.Id == id,
            cancelamento);
    }

    public Task<TEntidade?> BuscarAsync(Guid empresaId, Guid id, CancellationToken cancelamento)
    {
        return Consultar(empresaId).SingleOrDefaultAsync(entidade => entidade.Id == id, cancelamento);
    }

    public Task<TEntidade?> BuscarPrimeiroAsync(
        Guid empresaId,
        Expression<Func<TEntidade, bool>> criterio,
        CancellationToken cancelamento)
    {
        return Consultar(empresaId).Where(criterio).OrderBy(entidade => entidade.Id)
            .FirstOrDefaultAsync(cancelamento);
    }

    public Task<TEntidade?> BuscarMaisRecenteAsync<TChave>(
        Guid empresaId,
        Expression<Func<TEntidade, bool>> criterio,
        Expression<Func<TEntidade, TChave>> ordenarPor,
        CancellationToken cancelamento)
    {
        return Consultar(empresaId).Where(criterio)
            .OrderByDescending(ordenarPor)
            .ThenBy(entidade => entidade.Id)
            .FirstOrDefaultAsync(cancelamento);
    }

    public async Task<IReadOnlyList<TEntidade>> ListarAsync(
        Guid empresaId,
        int pagina,
        int tamanho,
        CancellationToken cancelamento)
    {
        return await Consultar(empresaId).OrderBy(entidade => entidade.Id)
            .Skip((pagina - 1) * tamanho)
            .Take(tamanho)
            .ToListAsync(cancelamento);
    }

    public void Adicionar(TEntidade entidade)
    {
        contexto.Set<TEntidade>().Add(entidade);
    }

    private IQueryable<TEntidade> Consultar(Guid empresaId)
    {
        return contexto.Set<TEntidade>().AsNoTracking().Where(entidade => entidade.EmpresaId == empresaId);
    }
}
