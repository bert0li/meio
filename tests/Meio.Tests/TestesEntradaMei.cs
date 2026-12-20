using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Meio.Application.Dtos.Mei;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Testes;

public sealed partial class TestesIdentidadeMeio
{
    private const string TokenNotificacaoTeste = "token-de-teste-sem-uso-fora-da-suite-0123456789";

    [TestMethod]
    public async Task TitularAcompanhaRevisaoEEditaSomenteAposConviteOuPagamentoConfirmado()
    {
        var conexao = Environment.GetEnvironmentVariable("MEIO_TESTE_IDENTIDADE_MYSQL");
        if (string.IsNullOrWhiteSpace(conexao))
        {
            Assert.Inconclusive("Configure MEIO_TESTE_IDENTIDADE_MYSQL com uma base migrada e descartável.");
        }

        var caixa = Directory.CreateTempSubdirectory("meio-entrada-");
        try
        {
            using var provedor = new AsaasDeTeste();
            using var baseApi = CriarApi(conexao!, caixa.FullName);
            using var fabrica = baseApi.WithWebHostBuilder(construtor =>
            {
                construtor.ConfigureAppConfiguration((_, configuracao) => configuracao.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Asaas:ChaveApi"] = "chave-ficticia",
                        ["Asaas:TokenWebhook"] = TokenNotificacaoTeste,
                        ["Asaas:OrigemRetorno"] = "https://homologacao.example.test",
                        ["Asaas:Sandbox"] = "true"
                    }));
                construtor.ConfigureServices(servicos =>
                    servicos.AddHttpClient("ClienteAsaas").ConfigurePrimaryHttpMessageHandler(() => provedor));
            });
            using var operador = CriarNavegador(fabrica);
            using var titularConvite = CriarNavegador(fabrica);
            using var titularPlano = CriarNavegador(fabrica);
            var operadorId = await PrepararTitularAsync(operador, caixa);
            await PrepararTitularAsync(titularConvite, caixa);
            await PrepararTitularAsync(titularPlano, caixa);
            await using var escopo = fabrica.Services.CreateAsyncScope();
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
            await banco.Set<Usuario>().Where(item => item.Id == operadorId)
                .ExecuteUpdateAsync(atualizacao => atualizacao.SetProperty(item => item.OperadorMei, true));

            await VerificarSeparacaoDePapeisAsync(operador, operadorId);
            using var acessoOperacao = await titularConvite.GetAsync("/api/operacao/mei/solicitacoes");
            Assert.AreEqual(HttpStatusCode.Forbidden, acessoOperacao.StatusCode);
            var empresaConvite = await AprovarEmpresaAsync(titularConvite, operador, true);
            var empresaPlano = await AprovarEmpresaAsync(titularPlano, operador, false);
            var rotaConvite = $"/api/mei/empresas/{empresaConvite}";
            var rotaPlano = $"/api/mei/empresas/{empresaPlano}";
            using var antes = await titularConvite.GetAsync(rotaConvite + "/tomadores");
            Assert.AreEqual(HttpStatusCode.Forbidden, antes.StatusCode);
            using var catalogoAntes = await titularConvite.GetAsync(rotaConvite + "/preparacao-nota/tomadores");
            Assert.AreEqual(HttpStatusCode.Forbidden, catalogoAntes.StatusCode);
            using var convite = await operador.PostAsJsonAsync(
                $"/api/operacao/mei/empresas/{empresaConvite}/convites", new
                {
                });
            Assert.AreEqual(HttpStatusCode.Created, convite.StatusCode);
            var conviteId = (await convite.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
            using var aceite = await titularConvite.PostAsync(rotaConvite + $"/convites/{conviteId}/aceite", null);
            Assert.AreEqual(HttpStatusCode.OK, aceite.StatusCode);
            await VerificarCadastrosAsync(titularConvite, rotaConvite);
            await VerificarPreparacaoNotaAsync(titularConvite, rotaConvite);
            await VerificarPainelAsync(titularConvite, titularPlano, operador, rotaConvite);

            using var iniciar = await titularPlano.PostAsync(rotaPlano + "/ativacao/checkout", null);
            Assert.AreEqual(HttpStatusCode.OK, iniciar.StatusCode);
            var iniciado = await iniciar.Content.ReadFromJsonAsync<JsonElement>();
            Assert.IsFalse(iniciado.GetProperty("ativo").GetBoolean());
            StringAssert.Contains(iniciado.GetProperty("enderecoCheckout").GetString(), "sandbox.asaas.com");
            Assert.AreEqual(39.90m, provedor.Valor);
            using var retomar = await titularPlano.PostAsync(rotaPlano + "/ativacao/checkout", null);
            Assert.AreEqual(HttpStatusCode.OK, retomar.StatusCode);
            Assert.AreEqual(1, provedor.Criacoes);
            using var pendente = await titularPlano.GetAsync(rotaPlano + "/servicos");
            Assert.AreEqual(HttpStatusCode.Forbidden, pendente.StatusCode);

            using var semCredencial = await NotificarAsync(titularPlano, provedor, "CHECKOUT_PAID", "PAID", false);
            Assert.AreEqual(HttpStatusCode.Unauthorized, semCredencial.StatusCode);
            using var pago = await NotificarAsync(titularPlano, provedor, "CHECKOUT_PAID", "PAID");
            Assert.AreEqual(HttpStatusCode.NoContent, pago.StatusCode);
            using var repeticao = await NotificarAsync(titularPlano, provedor, "CHECKOUT_PAID", "PAID");
            Assert.AreEqual(HttpStatusCode.NoContent, repeticao.StatusCode);
            using var atrasada = await NotificarAsync(titularPlano, provedor, "CHECKOUT_EXPIRED", "EXPIRED");
            Assert.AreEqual(HttpStatusCode.NoContent, atrasada.StatusCode);
            await VerificarCadastrosAsync(titularPlano, rotaPlano);
            using var outraEmpresa = await titularConvite.GetAsync(rotaPlano + "/servicos");
            Assert.AreEqual(HttpStatusCode.NotFound, outraEmpresa.StatusCode);
        }
        finally
        {
            caixa.Delete(recursive: true);
        }
    }

    private static async Task VerificarSeparacaoDePapeisAsync(HttpClient operador, Guid operadorId)
    {
        const string solicitacao = "/api/mei/solicitacao";
        using var consulta = await operador.GetAsync(solicitacao);
        Assert.AreEqual(HttpStatusCode.Forbidden, consulta.StatusCode);
        using var envio = await operador.PostAsync(solicitacao, null);
        Assert.AreEqual(HttpStatusCode.Forbidden, envio.StatusCode);
        using var empresas = await operador.GetAsync("/api/mei/empresas");
        Assert.AreEqual(HttpStatusCode.Forbidden, empresas.StatusCode);
        using var fila = await operador.GetAsync("/api/operacao/mei/solicitacoes");
        Assert.AreEqual(HttpStatusCode.OK, fila.StatusCode);

        using var vinculo = await operador.PostAsJsonAsync("/api/operacao/mei/empresas",
            new RequisicaoEmpresaVerificadaMei(operadorId, "11222333000181", "Empresa de teste", null,
                new DateOnly(2025, 1, 1), "CONFERENCIA-PERFIL-OPERADOR"));
        Assert.AreEqual(HttpStatusCode.NotFound, vinculo.StatusCode);
    }

    private static async Task VerificarPainelAsync(
        HttpClient titular, HttpClient outraConta, HttpClient operador, string rotaEmpresa)
    {
        foreach (var consulta in new[] { "/painel/resumo", "/painel/notas", "/painel/avisos", "/procuracoes" })
        {
            using var resposta = await titular.GetAsync(rotaEmpresa + consulta);
            Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode, await resposta.Content.ReadAsStringAsync());
        }

        const string rotaOperacao = "/api/operacao/mei";
        foreach (var consulta in new[] { "/clientes?busca=Estúdio", "/das-atrasado", "/notas-rejeitadas", "/encaminhamentos" })
        {
            using var resposta = await operador.GetAsync(rotaOperacao + consulta);
            Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode, await resposta.Content.ReadAsStringAsync());
        }

        using var adminRestrito = await operador.GetAsync(rotaOperacao + "/usuarios-internos");
        Assert.AreEqual(HttpStatusCode.Forbidden, adminRestrito.StatusCode);
        var rotaChamados = rotaEmpresa + "/chamados";
        using var aberto = await titular.PostAsJsonAsync(rotaChamados,
            new AbrirChamadoMei("Cadastro", "Mensagem do titular para o teste."));
        Assert.AreEqual(HttpStatusCode.Created, aberto.StatusCode);
        var chamado = await aberto.Content.ReadFromJsonAsync<JsonElement>();
        var id = chamado.GetProperty("id").GetGuid();
        using var isolado = await outraConta.GetAsync(rotaChamados + "/" + id);
        Assert.AreEqual(HttpStatusCode.NotFound, isolado.StatusCode);
        using var respostaOperador = await operador.PostAsJsonAsync(rotaOperacao + $"/chamados/{id}/mensagens",
            new ResponderChamadoMei("Retorno da equipe."));
        Assert.AreEqual(HttpStatusCode.NoContent, respostaOperador.StatusCode);
        var conversa = await titular.GetFromJsonAsync<JsonElement>(rotaChamados + "/" + id);
        Assert.AreEqual("Aberto", conversa.GetProperty("chamado").GetProperty("situacao").GetString());
        Assert.AreEqual(2, conversa.GetProperty("mensagens").GetArrayLength());
        Assert.IsTrue(conversa.GetProperty("mensagens")[1].GetProperty("daEquipe").GetBoolean());

        var rotaChamadoOperador = rotaOperacao + $"/chamados/{id}";
        using var aguardando = await operador.PatchAsJsonAsync(rotaChamadoOperador,
            new
            {
                situacao = nameof(SituacaoChamado.AguardandoCliente)
            });
        Assert.AreEqual(HttpStatusCode.NoContent, aguardando.StatusCode);
        using var novaRespostaEquipe = await operador.PostAsJsonAsync(rotaChamadoOperador + "/mensagens",
            new ResponderChamadoMei("Lembrete da equipe."));
        Assert.AreEqual(HttpStatusCode.NoContent, novaRespostaEquipe.StatusCode);
        var antes = await operador.GetFromJsonAsync<JsonElement>(rotaChamadoOperador);
        Assert.AreEqual("AguardandoCliente", antes.GetProperty("chamado").GetProperty("situacao").GetString());

        const string retorno = "Resposta do titular que retoma o atendimento.";
        using var respostaTitular = await titular.PostAsJsonAsync(rotaChamados + $"/{id}/mensagens",
            new ResponderChamadoMei(retorno));
        Assert.AreEqual(HttpStatusCode.NoContent, respostaTitular.StatusCode);
        var depois = await operador.GetFromJsonAsync<JsonElement>(rotaChamadoOperador);
        Assert.AreEqual("EmAtendimento", depois.GetProperty("chamado").GetProperty("situacao").GetString());
        Assert.AreEqual(4, depois.GetProperty("mensagens").GetArrayLength());
        Assert.AreEqual(retorno, depois.GetProperty("mensagens")[3].GetProperty("texto").GetString());

        const string pedidoDeDados = "A equipe pediu mais informações.";
        using var pedido = await operador.PostAsJsonAsync(rotaChamadoOperador + "/mensagens",
            new ResponderChamadoMei(pedidoDeDados));
        Assert.AreEqual(HttpStatusCode.NoContent, pedido.StatusCode);
        var retornoAoTitular = await titular.GetFromJsonAsync<JsonElement>(rotaChamados + "/" + id);
        Assert.AreEqual("AguardandoCliente", retornoAoTitular.GetProperty("chamado").GetProperty("situacao").GetString());
        Assert.AreEqual(5, retornoAoTitular.GetProperty("mensagens").GetArrayLength());
        Assert.AreEqual(pedidoDeDados, retornoAoTitular.GetProperty("mensagens")[4].GetProperty("texto").GetString());
        Assert.IsTrue(retornoAoTitular.GetProperty("mensagens")[4].GetProperty("daEquipe").GetBoolean());

        using var resolvido = await operador.PatchAsJsonAsync(rotaChamadoOperador,
            new
            {
                situacao = nameof(SituacaoChamado.Resolvido)
            });
        Assert.AreEqual(HttpStatusCode.NoContent, resolvido.StatusCode);
        using var bloqueado = await titular.PostAsJsonAsync(rotaChamados + $"/{id}/mensagens",
            new ResponderChamadoMei("O chamado resolvido recusa nova resposta."));
        Assert.AreEqual(HttpStatusCode.Conflict, bloqueado.StatusCode);
    }

    private static async Task<Guid> PrepararTitularAsync(HttpClient navegador, DirectoryInfo caixa)
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        using var cadastro = await EnviarFormularioAsync(navegador, "/identidade/cadastrar", "/identidade/cadastrar",
            new()
            {
                ["nome"] = "Conta de teste",
                ["email"] = email,
                ["senha"] = Senha
            });
        Assert.AreEqual(HttpStatusCode.OK, cadastro.StatusCode);
        var link = ObterLink(caixa, "confirmar");
        using var confirmacao = await EnviarFormularioAsync(
            navegador, link.PathAndQuery, link.AbsolutePath, ExtrairCamposLink(link));
        StringAssert.Contains(await confirmacao.Content.ReadAsStringAsync(), "E-mail confirmado.");
        foreach (var arquivo in caixa.GetFiles("*.eml"))
        {
            arquivo.Delete();
        }

        await EntrarAsync(navegador, email, Senha);
        using var termos = await EscreverApiAsync(navegador, "/api/acesso/termos",
            new()
            {
                ["versao"] = "teste",
                ["aceitou"] = "sim"
            });
        Assert.AreEqual(HttpStatusCode.SeeOther, termos.StatusCode);
        var conta = await navegador.GetFromJsonAsync<JsonElement>("/api/acesso/conta");
        return conta.GetProperty("id").GetGuid();
    }

    private static async Task<Guid> AprovarEmpresaAsync(HttpClient titular, HttpClient operador, bool pedirAjuste)
    {
        const string rota = "/api/mei/solicitacao";
        var fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var hoje = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, fuso).DateTime);
        var abertura = new DateOnly(hoje.Year, 1, 1);
        var pedido = new PedidoCadastroMei(CnpjFicticio(), "Estúdio de teste", null, abertura,
            !pedirAjuste, true, true, true, false, false, 1, 0, 0,
            FaturamentoMensalAno: Enumerable.Repeat(250m, hoje.Month).ToArray());
        using var envio = await titular.PostAsJsonAsync(rota, pedido);
        Assert.AreEqual(HttpStatusCode.OK, envio.StatusCode);
        var solicitacao = await envio.Content.ReadFromJsonAsync<JsonElement>();
        var rotaRevisao = "/api/operacao/mei/solicitacoes/" + solicitacao.GetProperty("id").GetGuid();
        if (pedirAjuste)
        {
            using var pendente = await operador.PatchAsJsonAsync(rotaRevisao,
                new
                {
                    situacao = "Aprovada",
                    referenciaVerificacao = "simulada"
                });
            Assert.AreEqual(HttpStatusCode.Conflict, pendente.StatusCode);
            using var ajuste = await operador.PatchAsJsonAsync(rotaRevisao,
                new
                {
                    situacao = "AjusteSolicitado",
                    motivo = "Confira o CNPJ ativo."
                });
            Assert.AreEqual(HttpStatusCode.OK, ajuste.StatusCode);
            using var reenvio = await titular.PostAsJsonAsync(rota, pedido with
            {
                CnpjAtivo = true
            });
            Assert.AreEqual(HttpStatusCode.OK, reenvio.StatusCode);
        }

        using var semAnexos = await operador.PatchAsJsonAsync(rotaRevisao,
            new
            {
                situacao = "Aprovada",
                referenciaVerificacao = "evidencia-ficticia"
            });
        Assert.AreEqual(HttpStatusCode.BadRequest, semAnexos.StatusCode);
        var anexo = new AnexoMei("comprovante.pdf", "application/pdf", Convert.ToBase64String("%PDF-1.4 teste"u8));
        using var aprovada = await operador.PatchAsJsonAsync(rotaRevisao,
            new
            {
                situacao = "Aprovada",
                referenciaVerificacao = "evidencia-ficticia",
                comprovanteInscricaoCnpj = anexo,
                consultaOptante = anexo with
                {
                    Nome = "optante.pdf"
                }
            });
        Assert.AreEqual(HttpStatusCode.OK, aprovada.StatusCode);
        var corpo = await aprovada.Content.ReadFromJsonAsync<JsonElement>();
        var empresaId = corpo.GetProperty("empresaId").GetGuid();
        var total = await titular.GetFromJsonAsync<JsonElement>($"/api/mei/empresas/{empresaId}/receitas/total");
        Assert.AreEqual(250m * hoje.Month, total.GetProperty("total").GetDecimal());
        return empresaId;
    }

    private static async Task VerificarCadastrosAsync(HttpClient titular, string rota)
    {
        using var tomador = await titular.PostAsJsonAsync(rota + "/tomadores", new
        {
            cnpj = CnpjFicticio(),
            nome = "Tomador fictício",
            codigoMunicipio = (string?)null
        });
        Assert.AreEqual(HttpStatusCode.Created, tomador.StatusCode);
        using var editarTomador = await titular.PatchAsJsonAsync(tomador.Headers.Location, new
        {
            nome = "Nome atualizado"
        });
        Assert.AreEqual(HttpStatusCode.OK, editarTomador.StatusCode);
        var tomadorAtualizado = await titular.GetFromJsonAsync<JsonElement>(tomador.Headers.Location);
        Assert.AreEqual("Nome atualizado", tomadorAtualizado.GetProperty("nome").GetString());

        using var servico = await titular.PostAsJsonAsync(rota + "/servicos", new
        {
            nome = "Serviço fictício",
            codigoTributacaoNacional = "010101",
            codigoMunicipio = "3550308",
            valorPadrao = 100m
        });
        Assert.AreEqual(HttpStatusCode.Created, servico.StatusCode);
        using var editarServico = await titular.PatchAsJsonAsync(servico.Headers.Location, new
        {
            nome = "Serviço fictício",
            codigoTributacaoNacional = "010101",
            codigoMunicipio = "3550308",
            valorPadrao = 120m
        });
        Assert.AreEqual(HttpStatusCode.OK, editarServico.StatusCode);
        var servicoAtualizado = await titular.GetFromJsonAsync<JsonElement>(servico.Headers.Location);
        Assert.AreEqual(120m, servicoAtualizado.GetProperty("valorPadrao").GetDecimal());
    }

    private static async Task VerificarPreparacaoNotaAsync(HttpClient titular, string rota)
    {
        var tomadores = await titular.GetFromJsonAsync<JsonElement>(
            rota + "/preparacao-nota/tomadores?busca=atualizado");
        var servicos = await titular.GetFromJsonAsync<JsonElement>(
            rota + "/preparacao-nota/servicos?busca=fictício");
        Assert.AreEqual(1, tomadores.GetArrayLength());
        Assert.AreEqual(1, servicos.GetArrayLength());
        var tomadorId = tomadores[0].GetProperty("id").GetGuid();
        var servicoId = servicos[0].GetProperty("id").GetGuid();
        var semConfirmacao = new RequisicaoPedidoNotaMei(tomadorId, servicoId, "Descrição fictícia.", 120m,
            new DateOnly(2026, 1, 2), Guid.NewGuid().ToString());
        var dados = semConfirmacao with
        {
            ConfirmaMesAnterior = true
        };

        var rotaRascunhos = rota + "/pedidos-nota";
        using var mesAnterior = await titular.PostAsJsonAsync(rotaRascunhos, semConfirmacao);
        Assert.AreEqual(HttpStatusCode.BadRequest, mesAnterior.StatusCode);
        StringAssert.Contains(await mesAnterior.Content.ReadAsStringAsync(), "serviço de mês anterior");
        using var rascunho = await titular.PostAsJsonAsync(rotaRascunhos, dados);
        Assert.AreEqual(HttpStatusCode.OK, rascunho.StatusCode);
        var registro = await rascunho.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual("Rascunho", registro.GetProperty("situacao").GetString());
        using var rascunhoRepetido = await titular.PostAsJsonAsync(rotaRascunhos, dados);
        Assert.AreEqual(HttpStatusCode.OK, rascunhoRepetido.StatusCode);
        var registroRepetido = await rascunhoRepetido.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(registro.GetProperty("id").GetGuid(), registroRepetido.GetProperty("id").GetGuid());

        var rotaAgendamentos = rota + "/agendamentos-nota";
        var agenda = new RequisicaoAgendamentoMei(tomadorId, servicoId, 120m,
            DiaDoMes: null, IdentificadorPedido: Guid.NewGuid());
        using var agendado = await titular.PostAsJsonAsync(rotaAgendamentos, agenda);
        Assert.AreEqual(HttpStatusCode.Created, agendado.StatusCode);
        using var agendamentoRepetido = await titular.PostAsJsonAsync(rotaAgendamentos, agenda);
        Assert.AreEqual(HttpStatusCode.Created, agendamentoRepetido.StatusCode);
        Assert.AreEqual(agendado.Headers.Location, agendamentoRepetido.Headers.Location);
        using var conflito = await titular.PostAsJsonAsync(rotaAgendamentos, agenda with
        {
            DiaDoMes = 15
        });
        Assert.AreEqual(HttpStatusCode.Conflict, conflito.StatusCode);
        var registros = await titular.GetFromJsonAsync<JsonElement>(rotaAgendamentos);
        Assert.AreEqual(1, registros.GetArrayLength());
        Assert.AreEqual(JsonValueKind.Null, registros[0].GetProperty("diaDoMes").ValueKind);

        using var pausa = await titular.PatchAsJsonAsync(agendado.Headers.Location + "/pausa",
            new RequisicaoPausaAgendamentoMei(true));
        Assert.AreEqual(HttpStatusCode.OK, pausa.StatusCode);
        var pausado = await pausa.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreNotEqual(JsonValueKind.Null, pausado.GetProperty("pausadoEm").ValueKind);
    }

    private static async Task<HttpResponseMessage> NotificarAsync(
        HttpClient cliente, AsaasDeTeste provedor, string evento, string situacao, bool autenticada = true)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/integracoes/asaas/eventos")
        {
            Content = JsonContent.Create(new
            {
                @event = evento,
                checkout = new
                {
                    id = AsaasDeTeste.Id,
                    externalReference = provedor.Referencia,
                    status = situacao
                }
            })
        };
        if (autenticada)
        {
            requisicao.Headers.Add("asaas-access-token", TokenNotificacaoTeste);
        }

        return await cliente.SendAsync(requisicao);
    }

    private static string CnpjFicticio()
    {
        var raiz = "TESTE" + Guid.NewGuid().ToString("N")[..7].ToUpperInvariant();
        return Enumerable.Range(0, 100).Select(numero => $"{raiz}{numero:D2}")
            .Single(Meio.Application.Validacoes.Mei.ValidadorCnpj.EhValido);
    }

    private sealed class AsaasDeTeste : HttpMessageHandler
    {
        public const string Id = "checkout-ficticio-1";
        public int Criacoes
        {
            get; private set;
        }
        public string? Referencia
        {
            get; private set;
        }
        public decimal Valor
        {
            get; private set;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage requisicao, CancellationToken cancelamento)
        {
            Assert.AreEqual("https://api-sandbox.asaas.com/v3/checkouts", requisicao.RequestUri?.AbsoluteUri);
            Assert.AreEqual(HttpMethod.Post, requisicao.Method);
            var dados = await requisicao.Content!.ReadFromJsonAsync<JsonElement>(cancelamento);
            Assert.AreEqual("MONTHLY", dados.GetProperty("subscription").GetProperty("cycle").GetString());
            Valor = dados.GetProperty("items")[0].GetProperty("value").GetDecimal();
            Referencia = dados.GetProperty("externalReference").GetString();
            Criacoes++;

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { id = Id, link = $"https://sandbox.asaas.com/checkoutSession/show/{Id}" })
            };
        }
    }
}
