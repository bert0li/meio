using Meio.Application.Persistencia;
using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Persistencia.Repositorios;

public sealed class RepositorioCadastro(ContextoBancoMeio contexto) : IRepositorioCadastro
{
    public Task<Usuario?> BuscarUsuarioAsync(Guid id, CancellationToken cancelamento)
    {
        return contexto.Set<Usuario>().SingleOrDefaultAsync(
            item => item.Id == id && item.DesativadoEm == null,
            cancelamento);
    }

    public async Task<(Usuario Usuario, string SenhaProtegida)?> BuscarCredencialAsync(
        string email,
        CancellationToken cancelamento)
    {
        var registro = await contexto.Set<Usuario>().AsNoTracking()
            .Where(item => item.Email == email && item.DesativadoEm == null)
            .Select(item => new
            {
                Usuario = item,
                Senha = EF.Property<string>(item, "SenhaProtegida")
            })
            .SingleOrDefaultAsync(cancelamento);

        return registro?.Senha is { } senha ? (registro.Usuario, senha) : null;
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

    public void AdicionarUsuario(Usuario usuario, string senhaProtegida)
    {
        contexto.Set<Usuario>().Add(usuario);
        contexto.Entry(usuario).Property("SenhaProtegida").CurrentValue = senhaProtegida;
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
