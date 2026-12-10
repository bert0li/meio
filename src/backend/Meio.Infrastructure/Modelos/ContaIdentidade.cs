using Meio.Domain.Entidade;
using Microsoft.AspNetCore.Identity;

namespace Meio.Infrastructure.Modelos;

public sealed class ContaIdentidade : IdentityUser<Guid>
{
    public Usuario? Perfil
    {
        get; init;
    }
}
