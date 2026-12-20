using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Meio.Api.Servicos.Fiscal;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Testes;

public sealed partial class TestesIdentidadeMeio
{
    [TestMethod]
    public async Task DasSimuladoPreservaGuiasEConfirmaSomenteDepoisDaConsulta()
    {
        var conexao = Environment.GetEnvironmentVariable("MEIO_TESTE_IDENTIDADE_MYSQL");
        if (string.IsNullOrWhiteSpace(conexao))
        {
            Assert.Inconclusive("Configure uma base MySQL migrada e descartável para o teste do DAS.");
        }

        var caixa = Directory.CreateTempSubdirectory("meio-das-");
        try
        {
            using var fabrica = CriarApi(conexao!, caixa.FullName);
            using var operador = CriarNavegador(fabrica);
            using var titular = CriarNavegador(fabrica);
            using var outroTitular = CriarNavegador(fabrica);
            var operadorId = await PrepararTitularAsync(operador, caixa);
            await PrepararTitularAsync(titular, caixa);
            await PrepararTitularAsync(outroTitular, caixa);
            await using var escopo = fabrica.Services.CreateAsyncScope();
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
            await banco.Set<Usuario>().Where(item => item.Id == operadorId)
                .ExecuteUpdateAsync(atualizar => atualizar.SetProperty(item => item.OperadorMei, true));

            var empresa = await AprovarEmpresaAsync(titular, operador, false);
            var baseFiscal = $"/api/mei/empresas/{empresa}";
            var rota = baseFiscal + "/das-simulado";
            var rotaAjuda = $"/api/ajuda/empresas/{empresa}";
            await VerificarAjudaAntesDaAtivacaoAsync(fabrica, titular, operador, outroTitular, rotaAjuda);
            var rotina = fabrica.Services.GetServices<IHostedService>().OfType<ProcessadorDasSimulado>().Single();
            await rotina.ProcessarAsync(CancellationToken.None);
            Assert.IsFalse(await banco.Set<EventoDasSimulado>().AnyAsync(item => item.EmpresaId == empresa));
            using var antesDaAtivacao = await titular.GetAsync(rota);
            Assert.AreEqual(HttpStatusCode.Forbidden, antesDaAtivacao.StatusCode);

            using var convite = await operador.PostAsJsonAsync($"/api/operacao/mei/empresas/{empresa}/convites", new
            {
            });
            var conviteId = (await LerRespostaAsync(convite, HttpStatusCode.Created)).GetProperty("id").GetGuid();
            using var aceite = await titular.PostAsync(baseFiscal + $"/convites/{conviteId}/aceite", null);
            aceite.EnsureSuccessStatusCode();

            var manuaisAtivos = await titular.GetFromJsonAsync<JsonElement>(rotaAjuda);
            Assert.IsTrue(TemManual(manuaisAtivos, "ativo-tomadores"));
            Assert.IsFalse(TemManual(manuaisAtivos, "das-teste-das"),
                "Manuais de teste ficam fora da área do titular sem Painel:FerramentasDeTeste.");
            Assert.IsFalse(TemManual(manuaisAtivos, "operacao-chamados"));

            await Task.WhenAll(rotina.ProcessarAsync(CancellationToken.None), rotina.ProcessarAsync(CancellationToken.None));
            var mesAutomatico = await VerificarGeracaoMensalAsync(titular, rota, rotina);
            Assert.AreEqual(1, await banco.Set<EventoDasSimulado>()
                .CountAsync(item => item.EmpresaId == empresa && item.MesReferencia == mesAutomatico));

            using var acessoOperador = await operador.GetAsync(rota);
            Assert.AreEqual(HttpStatusCode.Forbidden, acessoOperador.StatusCode);
            using var outraEmpresa = await outroTitular.GetAsync(rota);
            Assert.AreEqual(HttpStatusCode.NotFound, outraEmpresa.StatusCode);

            const string mes = "2026-01-01";
            var competencia = rota + "/" + mes;
            var dadosIniciais = new
            {
                GuiaAnteriorId = (Guid?)null
            };
            using var mesAnteriorAbertura = await titular.PostAsJsonAsync(rota + "/2025-12-01/guias", dadosIniciais);
            Assert.AreEqual(HttpStatusCode.BadRequest, mesAnteriorAbertura.StatusCode);
            using var inicial = await titular.PostAsJsonAsync(competencia + "/guias", dadosIniciais);
            var original = await LerRespostaAsync(inicial, HttpStatusCode.OK);
            var primeiraGuia = original.GetProperty("guias")[0];
            var primeiroId = primeiraGuia.GetProperty("id").GetGuid();
            Assert.AreEqual("PastDueWithoutConfirmation", original.GetProperty("situacao").GetString());
            using var repetirInicial = await titular.PostAsJsonAsync(competencia + "/guias", dadosIniciais);
            Assert.AreEqual(1, (await LerRespostaAsync(repetirInicial, HttpStatusCode.OK))
                .GetProperty("guias").GetArrayLength());

            var revisao = new
            {
                GuiaAnteriorId = primeiroId
            };
            using var atualizar = await titular.PostAsJsonAsync(competencia + "/guias", revisao);
            var atualizada = await LerRespostaAsync(atualizar, HttpStatusCode.OK);
            var guias = atualizada.GetProperty("guias");
            Assert.AreEqual(2, guias.GetArrayLength());
            var atualId = guias[0].GetProperty("id").GetGuid();
            Assert.AreNotEqual(primeiroId, atualId);
            Assert.AreEqual(primeiraGuia.GetProperty("vencimento").GetString(),
                guias[0].GetProperty("vencimento").GetString());
            Assert.AreEqual(primeiroId, guias[1].GetProperty("id").GetGuid());
            using var repetirAtualizacao = await titular.PostAsJsonAsync(competencia + "/guias", revisao);
            Assert.AreEqual(atualId, (await LerRespostaAsync(repetirAtualizacao, HttpStatusCode.OK))
                .GetProperty("guias")[0].GetProperty("id").GetGuid());

            using var pdf = await titular.GetAsync(rota + $"/guias/{atualId}/arquivo");
            pdf.EnsureSuccessStatusCode();
            Assert.AreEqual("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
            var textoPdf = Encoding.ASCII.GetString(await pdf.Content.ReadAsByteArrayAsync());
            StringAssert.StartsWith(textoPdf, "%PDF-1.4");
            StringAssert.Contains(textoPdf, "Sem validade fiscal");
            using var pdfIsolado = await outroTitular.GetAsync(rota + $"/guias/{atualId}/arquivo");
            Assert.AreEqual(HttpStatusCode.NotFound, pdfIsolado.StatusCode);

            var verificacoes = competencia + "/verificacoes-pagamento";
            using var consultar = await titular.PostAsync(verificacoes, null);
            var ausente = await LerRespostaAsync(consultar, HttpStatusCode.OK);
            Assert.AreEqual("NaoLocalizado", ausente.GetProperty("verificacao").GetString());
            using var pagar = await titular.PostAsync(competencia + $"/banco/{atualId}", null);
            var registrado = await LerRespostaAsync(pagar, HttpStatusCode.OK);
            Assert.IsTrue(registrado.GetProperty("pagamentoSimuladoNoBanco").GetBoolean());
            Assert.AreNotEqual("PaymentConfirmed", registrado.GetProperty("situacao").GetString());
            using var confirmar = await titular.PostAsync(verificacoes, null);
            var confirmado = await LerRespostaAsync(confirmar, HttpStatusCode.OK);
            Assert.AreEqual("PaymentConfirmed", confirmado.GetProperty("situacao").GetString());
            using var confirmarNovamente = await titular.PostAsync(verificacoes, null);
            confirmarNovamente.EnsureSuccessStatusCode();

            var ano = await titular.GetFromJsonAsync<JsonElement>(rota + "?ano=2026");
            var persistida = ano.GetProperty("competencias").EnumerateArray()
                .Single(item => item.GetProperty("mesReferencia").GetString() == mes);
            Assert.AreEqual("PaymentConfirmed", persistida.GetProperty("situacao").GetString());
            Assert.AreEqual(2, persistida.GetProperty("guias").GetArrayLength());
            Assert.AreEqual(5, await banco.Set<EventoDasSimulado>().CountAsync(
                item => item.EmpresaId == empresa && item.MesReferencia == new DateOnly(2026, 1, 1)));
            using var oficial = await titular.GetAsync(baseFiscal + "/das/" + mes);
            Assert.AreEqual(HttpStatusCode.NotFound, oficial.StatusCode);

            await VerificarConciliacaoPagtowebAsync(titular, outroTitular, rota, empresa, banco);
        }
        finally
        {
            caixa.Delete(recursive: true);
        }
    }

    private static async Task VerificarAjudaAntesDaAtivacaoAsync(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> fabrica,
        HttpClient titular, HttpClient operador, HttpClient outroTitular, string rotaAjuda)
    {
        using var visitante = CriarNavegador(fabrica);
        var publicos = await visitante.GetFromJsonAsync<JsonElement>("/api/ajuda/publica");
        Assert.IsTrue(TemManual(publicos, "publico-cadastrar"));
        Assert.IsFalse(TemManual(publicos, "titular-empresa"));
        using var proibido = await visitante.GetAsync(rotaAjuda);
        Assert.AreEqual(HttpStatusCode.Unauthorized, proibido.StatusCode);

        var empresaInativa = await titular.GetFromJsonAsync<JsonElement>(rotaAjuda);
        Assert.IsTrue(TemManual(empresaInativa, "titular-empresa"));
        Assert.IsFalse(TemManual(empresaInativa, "ativo-tomadores"));
        Assert.IsFalse(TemManual(empresaInativa, "das-teste-das"));
        using var empresaDeOutro = await outroTitular.GetAsync(rotaAjuda);
        Assert.AreEqual(HttpStatusCode.NotFound, empresaDeOutro.StatusCode);

        var internos = await operador.GetFromJsonAsync<JsonElement>("/api/ajuda/operacao");
        Assert.IsTrue(TemManual(internos, "operacao-chamados"));
        Assert.IsFalse(TemManual(internos, "administracao-usuarios"));
        using var titularNaOperacao = await titular.GetAsync("/api/ajuda/operacao");
        Assert.AreEqual(HttpStatusCode.Forbidden, titularNaOperacao.StatusCode);
    }

    private static bool TemManual(JsonElement catalogo, string id) =>
        catalogo.EnumerateArray().Any(manual => manual.GetProperty("id").GetString() == id);

    private static async Task VerificarConciliacaoPagtowebAsync(
        HttpClient titular, HttpClient outroTitular, string rota, Guid empresa, ContextoBancoMeio banco)
    {
        var mes = new DateOnly(2026, 2, 1);
        var competencia = rota + "/2026-02-01";
        using var guia = await titular.PostAsJsonAsync(competencia + "/guias", new
        {
            GuiaAnteriorId = (Guid?)null
        });
        var id = (await LerRespostaAsync(guia, HttpStatusCode.OK)).GetProperty("guias")[0].GetProperty("id").GetGuid();
        var conciliar = competencia + $"/guias/{id}/conciliacao-pagtoweb";

        using var outro = await outroTitular.PostAsync(conciliar, null);
        Assert.AreEqual(HttpStatusCode.NotFound, outro.StatusCode);
        using var guiaDivergente = await titular.PostAsync(competencia + $"/guias/{Guid.NewGuid()}/conciliacao-pagtoweb", null);
        Assert.AreEqual(HttpStatusCode.Conflict, guiaDivergente.StatusCode);

        using var consulta = await titular.PostAsync(conciliar, null);
        var pago = await LerRespostaAsync(consulta, HttpStatusCode.OK);
        Assert.AreEqual("PaymentConfirmed", pago.GetProperty("situacao").GetString());
        Assert.IsFalse(pago.GetProperty("pagamentoSimuladoNoBanco").GetBoolean());
        Assert.IsNotNull(pago.GetProperty("dataPagamento").GetString());
        using var repetir = await titular.PostAsync(conciliar, null);
        repetir.EnsureSuccessStatusCode();
        using var verificar = await titular.PostAsync(competencia + "/verificacoes-pagamento", null);
        var preservado = await LerRespostaAsync(verificar, HttpStatusCode.OK);
        Assert.AreEqual(pago.GetProperty("dataPagamento").GetString(), preservado.GetProperty("dataPagamento").GetString());
        Assert.AreEqual(2, await banco.Set<EventoDasSimulado>()
            .CountAsync(item => item.EmpresaId == empresa && item.MesReferencia == mes));
    }

    private static async Task<DateOnly> VerificarGeracaoMensalAsync(
        HttpClient titular, string rota, ProcessadorDasSimulado rotina)
    {
        var ano = await titular.GetFromJsonAsync<JsonElement>(rota);
        var mes = ano.GetProperty("competenciaEmDestaque").GetString();
        var competencia = ano.GetProperty("competencias")[0];
        Assert.AreEqual(mes, competencia.GetProperty("mesReferencia").GetString());
        var guias = competencia.GetProperty("guias");
        Assert.AreEqual(1, guias.GetArrayLength());
        Assert.IsTrue(guias[0].GetProperty("geradaAutomaticamente").GetBoolean());
        var id = guias[0].GetProperty("id").GetGuid();

        await rotina.ProcessarAsync(CancellationToken.None);
        var recarregado = await titular.GetFromJsonAsync<JsonElement>(rota);
        var guiasRecarregadas = recarregado.GetProperty("competencias")[0].GetProperty("guias");
        Assert.AreEqual(1, guiasRecarregadas.GetArrayLength());
        Assert.AreEqual(id, guiasRecarregadas[0].GetProperty("id").GetGuid());
        return DateOnly.ParseExact(mes!, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }
}
