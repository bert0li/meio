using Meio.Domain.Entidade;

namespace Meio.Application.Persistencia;

public interface IRepositorioCadastro
{
    Task<Usuario?> BuscarUsuarioAsync(Guid id, CancellationToken cancelamento);

    Task<(Usuario Usuario, string SenhaProtegida)?> BuscarCredencialAsync(
        string email,
        CancellationToken cancelamento);

    Task<bool> TemAcessoAsync(Guid usuarioId, Guid empresaId, RegimeFiscal regime, CancellationToken cancelamento);

    Task<IReadOnlyList<Empresa>> BuscarEmpresasAsync(
        Guid usuarioId,
        RegimeFiscal regime,
        CancellationToken cancelamento);

    Task<Empresa?> BuscarEmpresaAsync(Guid empresaId, RegimeFiscal regime, CancellationToken cancelamento);

    void AdicionarUsuario(Usuario usuario, string senhaProtegida);

    void AdicionarEmpresa(Empresa empresa, VinculoEmpresa vinculo);

    void AdicionarTriagem(Triagem triagem);
}
