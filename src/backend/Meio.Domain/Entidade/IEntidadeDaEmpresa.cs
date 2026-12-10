namespace Meio.Domain.Entidade;

/// <summary>Registro cuja persistência é isolada pela empresa titular.</summary>
public interface IEntidadeDaEmpresa
{
    Guid Id
    {
        get;
    }
    Guid EmpresaId
    {
        get;
    }
}
