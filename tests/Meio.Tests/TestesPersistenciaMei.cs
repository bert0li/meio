using AutoMapper;
using Meio.Application.Dtos.Mei;
using Meio.Application.Mapeamentos;
using Meio.Application.Validacoes.Mei;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Testes;

[TestClass]
public sealed class TestesPersistenciaMei
{
    [TestMethod]
    [DataRow("00000000E08G12", true)]
    [DataRow("00000000E08G19", false)]
    [DataRow("04252011000110", true)]
    [DataRow("00000000000000", false)]
    public void ValidaCnpjNumericoEAlfanumerico(string cnpj, bool valido)
    {
        Assert.AreEqual(valido, ValidadorCnpj.EhValido(cnpj));
    }

    [TestMethod]
    public void TodosOsMapasDeEntidadeParaDtoSaoValidos()
    {
        var configuracao = new MapperConfiguration(
            opcoes => opcoes.AddProfile<PerfilMapeamentoMei>(),
            NullLoggerFactory.Instance);

        configuracao.AssertConfigurationIsValid();
    }

    [TestMethod]
    public void RelacionamentosInternosExigemAMesmaEmpresa()
    {
        var opcoes = new DbContextOptionsBuilder<ContextoBancoMeio>()
            .UseMySQL("Server=localhost;Database=meio_teste;User ID=teste;Password=teste")
            .Options;
        using var contexto = new ContextoBancoMeio(opcoes);

        var pedido = contexto.Model.FindEntityType(typeof(PedidoNotaFiscal))!;
        var tomador = pedido.GetForeignKeys().Single(chave => chave.PrincipalEntityType.ClrType == typeof(Tomador));

        CollectionAssert.AreEqual(
            new[] { nameof(PedidoNotaFiscal.EmpresaId), nameof(PedidoNotaFiscal.TomadorId) },
            tomador.Properties.Select(propriedade => propriedade.Name).ToArray());
        Assert.AreEqual(29, contexto.Model.GetEntityTypes().Count(entidade =>
            entidade.ClrType.Namespace == typeof(Usuario).Namespace));
    }
}
