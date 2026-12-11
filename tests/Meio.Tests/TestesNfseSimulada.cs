using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Meio.Application.Dtos.Mei;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Testes;

public sealed partial class TestesIdentidadeMeio
{
    [TestMethod]
    public async Task EmiteAvulsaEAgendadaSemDuplicarEExigeConfirmacaoParaNotaRetida()
    {
        var conexao = Environment.GetEnvironmentVariable("MEIO_TESTE_IDENTIDADE_MYSQL");
        if (string.IsNullOrWhiteSpace(conexao))
        {
            Assert.Inconclusive("Configure uma base MySQL migrada e descartável para o teste de emissão.");
        }

        var caixa = Directory.CreateTempSubdirectory("meio-nfse-");
        try
        {
            using var fabrica = CriarApi(conexao!, caixa.FullName);
            using var operador = CriarNavegador(fabrica);
            using var titular = CriarNavegador(fabrica);
            var operadorId = await PrepararTitularAsync(operador, caixa);
            await PrepararTitularAsync(titular, caixa);
            await using var escopo = fabrica.Services.CreateAsyncScope();
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
            await banco.Set<Usuario>().Where(item => item.Id == operadorId)
                .ExecuteUpdateAsync(atualizar => atualizar.SetProperty(item => item.OperadorMei, true));

            var empresa = await AprovarEmpresaAsync(titular, operador, false);
            var rota = $"/api/mei/empresas/{empresa}";
            var fiscal = rota + "/nfse-simulada";
            using var convite = await operador.PostAsJsonAsync($"/api/operacao/mei/empresas/{empresa}/convites", new
            {
            });
            convite.EnsureSuccessStatusCode();
            var conviteId = (await convite.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            using var aceite = await titular.PostAsync(rota + $"/convites/{conviteId}/aceite", null);
            aceite.EnsureSuccessStatusCode();
            await VerificarCadastrosAsync(titular, rota);

            var tomadores = await titular.GetFromJsonAsync<JsonElement>(rota + "/tomadores");
            var servicos = await titular.GetFromJsonAsync<JsonElement>(rota + "/servicos");
            var tomador = tomadores[0].GetProperty("id").GetGuid();
            var servico = servicos[0].GetProperty("id").GetGuid();
            var fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
            var hoje = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, fuso).DateTime);

            using var rascunho = await titular.PostAsJsonAsync(rota + "/pedidos-nota",
                new RequisicaoPedidoNotaMei(tomador, servico, "Emissão avulsa de teste.", 120m, hoje, Guid.NewGuid().ToString()));
            var pedido = await LerRespostaAsync(rascunho, HttpStatusCode.OK);
            var avulsaId = pedido.GetProperty("id").GetGuid();
            Assert.AreEqual("Rascunho", pedido.GetProperty("situacao").GetString());

            using var isolado = await operador.PostAsync(fiscal + $"/pedidos/{avulsaId}/confirmar", null);
            Assert.AreEqual(HttpStatusCode.Forbidden, isolado.StatusCode);
            using var confirmar = await titular.PostAsync(fiscal + $"/pedidos/{avulsaId}/confirmar", null);
            await LerRespostaAsync(confirmar, HttpStatusCode.Accepted);
            using var confirmarNovamente = await titular.PostAsync(fiscal + $"/pedidos/{avulsaId}/confirmar", null);
            await LerRespostaAsync(confirmarNovamente, HttpStatusCode.Accepted);
            await AguardarNotaSimuladaAsync(titular, rota, avulsaId);

            var agendaId = Guid.NewGuid();
            var caminhoAgenda = fiscal + $"/agendamentos/{agendaId}";
            var dados = new CadastroAgendamentoTeste(tomador, servico, 200m, null, "DiaDoEnvio", null);
            using var cadastro = await titular.PostAsJsonAsync(caminhoAgenda, dados);
            await LerRespostaAsync(cadastro, HttpStatusCode.Created);

            using var pausa = await titular.PatchAsJsonAsync(
                rota + $"/agendamentos-nota/{agendaId}/pausa", new RequisicaoPausaAgendamentoMei(true));
            pausa.EnsureSuccessStatusCode();
            using var bloqueada = await titular.PostAsync(caminhoAgenda + "/simular", null);
            Assert.AreEqual(HttpStatusCode.Conflict, bloqueada.StatusCode);
            using var retomada = await titular.PatchAsJsonAsync(
                rota + $"/agendamentos-nota/{agendaId}/pausa", new RequisicaoPausaAgendamentoMei(false));
            retomada.EnsureSuccessStatusCode();

            using var simular = await titular.PostAsync(caminhoAgenda + "/simular", null);
            var agendadaId = (await LerRespostaAsync(simular, HttpStatusCode.Accepted)).GetProperty("id").GetGuid();
            using var repetir = await titular.PostAsync(caminhoAgenda + "/simular", null);
            Assert.AreEqual(agendadaId,
                (await LerRespostaAsync(repetir, HttpStatusCode.Accepted)).GetProperty("id").GetGuid());
            await AguardarNotaSimuladaAsync(titular, rota, agendadaId);

            var retidaAgendaId = Guid.NewGuid();
            var caminhoRetida = fiscal + $"/agendamentos/{retidaAgendaId}";
            var dadosRetida = dados with
            {
                DiaDoMes = 1,
                RegraPrestacao = "UltimoDia"
            };
            using var cadastrarRetida = await titular.PostAsJsonAsync(caminhoRetida, dadosRetida);
            await LerRespostaAsync(cadastrarRetida, HttpStatusCode.Created);
            var revisao = await BuscarRevisaoAgendaAsync(titular, rota, retidaAgendaId);
            using var editar = await titular.PatchAsJsonAsync(caminhoRetida, dadosRetida with
            {
                Valor = 210m,
                Revisao = revisao
            });
            Assert.IsTrue((await LerRespostaAsync(editar, HttpStatusCode.OK)).GetProperty("reautorizacaoPendente").GetBoolean());

            using var simularRetida = await titular.PostAsync(caminhoRetida + "/simular", null);
            var notaRetida = await LerRespostaAsync(simularRetida, HttpStatusCode.Accepted);
            var retidaId = notaRetida.GetProperty("id").GetGuid();
            var caminhoNota = fiscal + $"/pedidos/{retidaId}";
            Assert.AreEqual("AguardandoAutorizacao", notaRetida.GetProperty("situacao").GetString());
            using var recusada = await titular.PostAsync(caminhoNota + "/confirmar", null);
            Assert.AreEqual(HttpStatusCode.Conflict, recusada.StatusCode);

            var revisaoFinal = await BuscarRevisaoAgendaAsync(titular, rota, retidaAgendaId);
            using var reautorizar = await titular.PostAsJsonAsync(
                caminhoRetida + "/autorizar", new
                {
                    revisao = revisaoFinal
                });
            Assert.AreEqual(HttpStatusCode.NoContent, reautorizar.StatusCode);
            using var corrigir = await titular.PatchAsJsonAsync(
                caminhoNota + "/prestacao", new
                {
                    dataPrestacao = hoje
                });
            Assert.AreEqual(HttpStatusCode.NoContent, corrigir.StatusCode);
            var aindaRetida = await titular.GetFromJsonAsync<JsonElement>(rota + $"/pedidos-nota/{retidaId}");
            Assert.AreEqual("AguardandoAutorizacao", aindaRetida.GetProperty("situacao").GetString());

            using var liberarRetida = await titular.PostAsync(caminhoNota + "/confirmar", null);
            await LerRespostaAsync(liberarRetida, HttpStatusCode.Accepted);
            await AguardarNotaSimuladaAsync(titular, rota, retidaId);

            var autorizadas = await banco.Set<NotaFiscal>().CountAsync(item => item.EmpresaId == empresa && item.Simulada);
            Assert.AreEqual(3, autorizadas);
        }
        finally
        {
            caixa.Delete(recursive: true);
        }
    }

    private static async Task<JsonElement> LerRespostaAsync(HttpResponseMessage resposta, HttpStatusCode esperado)
    {
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.AreEqual(esperado, resposta.StatusCode, corpo);
        using var json = JsonDocument.Parse(corpo);
        return json.RootElement.Clone();
    }

    private static async Task<Guid> BuscarRevisaoAgendaAsync(HttpClient titular, string rota, Guid id)
    {
        var agenda = await titular.GetFromJsonAsync<JsonElement>(rota + $"/agendamentos-nota/{id}");
        return agenda.GetProperty("revisao").GetGuid();
    }

    private static async Task AguardarNotaSimuladaAsync(HttpClient titular, string rota, Guid id)
    {
        using var tempo = new CancellationTokenSource(TimeSpan.FromSeconds(18));
        using var intervalo = new PeriodicTimer(TimeSpan.FromMilliseconds(400));
        do
        {
            var notas = await titular.GetFromJsonAsync<JsonElement>(
                rota + "/painel/notas?situacao=Autorizado", tempo.Token);
            var nota = notas.EnumerateArray().FirstOrDefault(item => item.GetProperty("id").GetGuid() == id);
            if (nota.ValueKind != JsonValueKind.Undefined)
            {
                Assert.IsTrue(nota.GetProperty("simulada").GetBoolean());
                StringAssert.StartsWith(nota.GetProperty("chaveAcesso").GetString(), "SIMULADA-");
                return;
            }
        }
        while (await intervalo.WaitForNextTickAsync(tempo.Token));
    }

    private sealed record CadastroAgendamentoTeste(
        Guid TomadorId, Guid ServicoPrestadoId, decimal Valor, int? DiaDoMes,
        string RegraPrestacao, int? DiaPrestacao, Guid? Revisao = null);
}
