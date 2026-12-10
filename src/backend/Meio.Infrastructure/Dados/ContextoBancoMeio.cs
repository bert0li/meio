using Meio.Infrastructure.Mapeamentos;
using Meio.Infrastructure.Modelos;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;
using OpenIddict.EntityFrameworkCore.Models;

namespace Meio.Infrastructure.Dados;

public sealed class ContextoBancoMeio(DbContextOptions<ContextoBancoMeio> opcoes) : IdentityUserContext<ContaIdentidade, Guid>(opcoes)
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
        base.OnModelCreating(modelo);
        modelo.UseOpenIddict();
        var identidades = modelo.Entity<ContaIdentidade>();
        identidades.ToTable("identidades_usuario");
        identidades.Property(conta => conta.PasswordHash).HasMaxLength(512);
        identidades.HasOne(conta => conta.Perfil)
            .WithOne()
            .HasForeignKey<ContaIdentidade>(conta => conta.Id)
            .OnDelete(DeleteBehavior.Restrict);
        ConfigurarTextosIdentidade(modelo);
        modelo.HasCharSet("utf8mb4");
        modelo.ApplyConfigurationsFromAssembly(typeof(ContextoBancoMeio).Assembly);
    }

    private static void ConfigurarTextosIdentidade(ModelBuilder modelo)
    {
        // Códigos, permissões e listas JSON do emissor podem ultrapassar o limite comum de texto do Meio.
        var aplicacao = modelo.Entity<OpenIddictEntityFrameworkCoreApplication>();
        aplicacao.Property(item => item.Id).HasMaxLength(64);
        aplicacao.Property(item => item.Permissions).HasColumnType("longtext").Metadata.SetMaxLength(null);
        aplicacao.Property(item => item.RedirectUris).HasColumnType("longtext").Metadata.SetMaxLength(null);
        aplicacao.Property(item => item.Requirements).HasColumnType("longtext").Metadata.SetMaxLength(null);
        aplicacao.Property(item => item.ClientSecret).HasMaxLength(512);
        var token = modelo.Entity<OpenIddictEntityFrameworkCoreToken>();
        token.Property(item => item.Id).HasMaxLength(64);
        token.Property<string>("ApplicationId").HasMaxLength(64);
        token.Property<string>("AuthorizationId").HasMaxLength(64);
        token.Property(item => item.Payload).HasColumnType("longtext").Metadata.SetMaxLength(null);

        var autorizacao = modelo.Entity<OpenIddictEntityFrameworkCoreAuthorization>();
        autorizacao.Property(item => item.Id).HasMaxLength(64);
        autorizacao.Property<string>("ApplicationId").HasMaxLength(64);
        autorizacao.Property(item => item.Scopes).HasColumnType("longtext").Metadata.SetMaxLength(null);
    }
}
