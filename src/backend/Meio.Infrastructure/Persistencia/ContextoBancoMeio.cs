using Meio.Infrastructure.Persistencia.Mapeamentos;
using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;

namespace Meio.Infrastructure.Persistencia;

public sealed class ContextoBancoMeio(DbContextOptions<ContextoBancoMeio> opcoes) : DbContext(opcoes)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configuracao)
    {
        configuracao.Properties<DateTimeOffset>()
            .HaveConversion<ConversorInstanteUtc>()
            .HaveColumnType("datetime(6)");

        configuracao.Properties<DateOnly>()
            .HaveConversion<ConversorDataCivil>()
            .HaveColumnType("date");
        configuracao.Properties<decimal>().HavePrecision(19, 2);
        configuracao.Properties<string>().HaveMaxLength(255);
    }

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.HasCharSet("utf8mb4");
        MapeamentoCadastro.Configurar(modelo);
        MapeamentoNotas.Configurar(modelo);
        MapeamentoFinanceiro.Configurar(modelo);
        MapeamentoOperacao.Configurar(modelo);
    }
}
