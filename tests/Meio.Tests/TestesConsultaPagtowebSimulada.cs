using System.Text.Json;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Integracoes.Das;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Testes;

[TestClass]
public sealed class TestesConsultaPagtowebSimulada
{
    private const string Documento = "7082220904976000";
    private static readonly DateOnly Competencia = new(2022, 11, 1);
    private static readonly DateOnly Emissao = new(2022, 12, 1);
    private static readonly DateOnly Hoje = new(2022, 12, 20);

    [TestMethod]
    public void LeDataDeArrecadacaoDoExemploOficial()
    {
        var retorno = MontarRetorno();

        var data = ConsultaPagtowebSimulada.LerPagamento(retorno, Documento, Competencia, 151.44m, Emissao, Hoje);

        Assert.AreEqual(new DateOnly(2022, 12, 19), data);
    }

    [TestMethod]
    public void UsaAEmissaoDaGuiaAtualizadaQuandoOVencimentoJaPassou()
    {
        var emissao = new DateOnly(2022, 12, 23);
        var guia = new EventoDasSimulado
        {
            Id = Guid.NewGuid(),
            EmpresaId = Guid.NewGuid(),
            MesReferencia = Competencia,
            Revisao = 2,
            Tipo = TipoEventoDasSimulado.GuiaEmitida,
            UsuarioId = Guid.NewGuid(),
            OcorridoEm = new DateTimeOffset(2022, 12, 23, 15, 0, 0, TimeSpan.Zero),
            Vencimento = new DateOnly(2022, 12, 20),
            LimiteAcolhimento = emissao,
            Valor = 101.25m
        };

        var consulta = new ConsultaPagtowebSimulada();

        Assert.AreEqual(emissao, consulta.LocalizarPagamento(guia, emissao, emissao.AddDays(1)));
        Assert.IsNull(consulta.LocalizarPagamento(guia, emissao, emissao.AddDays(-1)));
    }

    [TestMethod]
    [DataRow("4", "151", "7082220904976000", "2022-11-01", "2022-12-19", 1)]
    [DataRow("9", "481", "7082220904976000", "2022-11-01", "2022-12-19", 1)]
    [DataRow("9", "151", "outro-documento", "2022-11-01", "2022-12-19", 1)]
    [DataRow("9", "151", "7082220904976000", "2022-10-01", "2022-12-19", 1)]
    [DataRow("9", "151", "7082220904976000", "2022-11-01", "2022-12-21", 1)]
    [DataRow("9", "151", "7082220904976000", "2022-11-01", "2022-11-30", 1)]
    [DataRow("9", "151", "7082220904976000", "2022-11-01", "2022-12-19", 2)]
    public void DescartaPagamentoDivergenteOuAmbiguo(
        string tipo, string receita, string documento, string competencia, string arrecadacao, int quantidade)
    {
        var retorno = MontarRetorno(tipo, receita, documento, competencia, arrecadacao, quantidade);

        Assert.IsNull(ConsultaPagtowebSimulada.LerPagamento(retorno, Documento, Competencia, 151.44m, Emissao, Hoje));
    }

    [TestMethod]
    public void DescartaValorDivergenteEEnvelopesInvalidos()
    {
        Assert.IsNull(ConsultaPagtowebSimulada.LerPagamento(MontarRetorno(), Documento, Competencia, 85m, Emissao, Hoje));
        Assert.IsNull(ConsultaPagtowebSimulada.LerPagamento("{", Documento, Competencia, 151.44m, Emissao, Hoje));
        Assert.IsNull(ConsultaPagtowebSimulada.LerPagamento(
            """{"status":502,"dados":"[]"}""", Documento, Competencia, 151.44m, Emissao, Hoje));
    }

    private static string MontarRetorno(
        string tipo = "9",
        string receita = "151",
        string documento = Documento,
        string competencia = "2022-11-01",
        string arrecadacao = "2022-12-19",
        int quantidade = 1)
    {
        var pagamento = new
        {
            numeroDocumento = documento,
            tipo = new
            {
                codigo = tipo
            },
            periodoApuracao = competencia + "T00:00:00-03:00",
            dataArrecadacao = arrecadacao + "T00:00:00-03:00",
            valorTotal = 151.44m,
            desmembramentos = new[] { new { receitaPrincipal = new { codigo = receita } } }
        };

        return JsonSerializer.Serialize(new
        {
            status = 200,
            dados = JsonSerializer.Serialize(Enumerable.Repeat(pagamento, quantidade))
        });
    }
}
