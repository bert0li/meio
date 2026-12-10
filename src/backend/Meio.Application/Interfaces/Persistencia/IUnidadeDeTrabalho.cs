using Meio.Domain.Entidade;

namespace Meio.Application.Interfaces.Persistencia;

public interface IUnidadeDeTrabalho
{
    void RegistrarAuditoria(RegistroAuditoria registro);

    /// <summary>Grava a operação e a auditoria. Retorna falso em conflito de unicidade.</summary>
    Task<bool> SalvarAsync(CancellationToken cancelamento);
}
