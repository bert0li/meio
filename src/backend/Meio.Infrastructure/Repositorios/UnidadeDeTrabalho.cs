using Meio.Application.Interfaces.Persistencia;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace Meio.Infrastructure.Repositorios;

public sealed class UnidadeDeTrabalho(ContextoBancoMeio contexto) : IUnidadeDeTrabalho
{
    public void RegistrarAuditoria(RegistroAuditoria registro)
    {
        contexto.Set<RegistroAuditoria>().Add(registro);
    }

    public async Task<bool> SalvarAsync(CancellationToken cancelamento)
    {
        try
        {
            await contexto.SaveChangesAsync(cancelamento);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            contexto.ChangeTracker.Clear();
            return false;
        }
        catch (DbUpdateException excecao) when (excecao.InnerException is MySqlException { Number: 1062 })
        {
            contexto.ChangeTracker.Clear();
            return false;
        }
    }
}
