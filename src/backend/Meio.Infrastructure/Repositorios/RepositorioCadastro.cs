using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Repositorios;

public sealed class RepositorioCadastro(ContextoBancoMeio contexto) : IRepositorioCadastro
{
    public Task<Usuario?> BuscarUsuarioAsync(Guid id, CancellationToken cancelamento)
    {
        return contexto.Set<Usuario>().AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == id && item.DesativadoEm == null,
            cancelamento);
    }

    public Task<bool> TemAcessoAsync(
        Guid usuarioId,
        Guid empresaId,
        RegimeFiscal regime,
        CancellationToken cancelamento)
    {
        return ConsultarEmpresas(usuarioId, regime).AnyAsync(item => item.Id == empresaId, cancelamento);
    }

    public async Task<IReadOnlyList<Empresa>> BuscarEmpresasAsync(
        Guid usuarioId,
        RegimeFiscal regime,
        CancellationToken cancelamento)
    {
        return await ConsultarEmpresas(usuarioId, regime)
            .OrderBy(item => item.RazaoSocial)
            .ThenBy(item => item.Id)
            .ToListAsync(cancelamento);
    }

    public Task<Empresa?> BuscarEmpresaAsync(Guid empresaId, RegimeFiscal regime, CancellationToken cancelamento)
    {
        return contexto.Set<Empresa>().AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == empresaId && item.RegimeFiscal == regime,
            cancelamento);
    }

    public void AdicionarEmpresa(Empresa empresa, VinculoEmpresa vinculo)
    {
        contexto.Set<Empresa>().Add(empresa);
        contexto.Set<VinculoEmpresa>().Add(vinculo);
    }

    public void AdicionarTriagem(Triagem triagem)
    {
        contexto.Set<Triagem>().Add(triagem);
    }

    private IQueryable<Empresa> ConsultarEmpresas(Guid usuarioId, RegimeFiscal regime)
    {
        return contexto.Set<Empresa>().AsNoTracking().Where(empresa =>
            empresa.RegimeFiscal == regime &&
            contexto.Set<Usuario>().Any(usuario => usuario.Id == usuarioId && usuario.DesativadoEm == null) &&
            contexto.Set<VinculoEmpresa>().Any(vinculo =>
                vinculo.UsuarioId == usuarioId && vinculo.EmpresaId == empresa.Id && vinculo.RevogadoEm == null));
    }
}
