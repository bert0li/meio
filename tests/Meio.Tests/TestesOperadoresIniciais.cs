using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Meio.Application.Dtos.Mei;
using Meio.Api.Servicos.Acesso;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Meio.Infrastructure.Modelos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Meio.Testes;

public sealed partial class TestesIdentidadeMeio
{
    [TestMethod]
    public async Task InicializacaoLocalCriaUmAdministradorEPreservaSenhaAlterada()
    {
        var conexao = ConexaoOperadores();
        var primeiro = EmailOperadorTeste();
        var segundo = EmailOperadorTeste();
        var pasta = Directory.CreateTempSubdirectory("meio-operadores-dev-");
        try
        {
            var correio = new CorreioOperadoresProva();
            using (var desligada = CriarApiOperadores(conexao, pasta, "Development", primeiro, correio,
                       habilitar: false))
            {
                Assert.AreEqual(0, (await LerOperadoresAsync(desligada, primeiro, segundo)).Length);
            }

            using (var inicial = CriarApiOperadores(conexao, pasta, "Development", primeiro, correio))
            {
                var operadores = await LerOperadoresAsync(inicial, primeiro, segundo);
                Assert.AreEqual(1, operadores.Length);
                Assert.IsTrue(operadores.All(conta => conta.EmailConfirmed && conta.PasswordHash is not null
                    && conta.Perfil is { OperadorMei: true, EhAdm: true, EmailConfirmadoEm: not null, DesativadoEm: null }));
                Assert.AreEqual(0, correio.Mensagens.Count);

                using var navegador = CriarNavegador(inicial);
                await EntrarAsync(navegador, primeiro, Senha);
                await ConfirmarTermosOperadorAsync(navegador);
                using var alteracao = await navegador.PostAsJsonAsync("/api/acesso/alterar-senha", new
                {
                    senhaAtual = Senha,
                    novaSenha = NovaSenha
                });
                Assert.AreEqual(HttpStatusCode.NoContent, alteracao.StatusCode);
            }

            using var reiniciada = CriarApiOperadores(conexao, pasta, "Development", primeiro, correio);
            using var depois = CriarNavegador(reiniciada);
            await EntrarAsync(depois, primeiro, NovaSenha);
            Assert.AreEqual(1, (await LerOperadoresAsync(reiniciada, primeiro, segundo)).Length);
            Assert.AreEqual(0, correio.Mensagens.Count);
        }
        finally
        {
            await LimparPermissoesDeTesteAsync(conexao, pasta, primeiro);
            pasta.Delete(recursive: true);
        }
    }

    [TestMethod]
    public async Task ProducaoConcorreSemDuplicarEAtivaPorLinkComReenvioQuandoSolicitado()
    {
        var conexao = ConexaoOperadores();
        var primeiro = EmailOperadorTeste();
        var segundo = EmailOperadorTeste();
        var pasta = Directory.CreateTempSubdirectory("meio-operadores-prod-");
        try
        {
            var correio = new CorreioOperadoresProva(primeiro);
            using var fabrica = CriarApiOperadores(conexao, pasta, "Production", primeiro, correio);
            using var concorrente = CriarApiOperadores(conexao, pasta, "Production", primeiro, correio);
            await Task.WhenAll(Task.Run(() => _ = fabrica.Services), Task.Run(() => _ = concorrente.Services));

            var contas = await LerOperadoresAsync(fabrica, primeiro);
            Assert.AreEqual(1, contas.Length);
            Assert.IsTrue(contas.All(conta => !conta.EmailConfirmed && conta.PasswordHash is null
                && conta.Perfil is { OperadorMei: true, EhAdm: true, EmailConfirmadoEm: null }));
            CollectionAssert.AreEqual(new[] { primeiro }, correio.Tentativas.ToArray());
            Assert.AreEqual(0, correio.Mensagens.Count);
            using var navegador = CriarNavegador(fabrica);
            using var loginPendente = await navegador.PostAsJsonAsync("/api/acesso/entrar", new
            {
                email = primeiro,
                senha = Senha
            });
            Assert.AreEqual(HttpStatusCode.Unauthorized, loginPendente.StatusCode);

            using var inicializacaoPosterior = CriarApiOperadores(conexao, pasta, "Production", primeiro, correio);
            using var reiniciado = CriarNavegador(inicializacaoPosterior);
            Assert.AreEqual(1, correio.Tentativas.Count);
            await ReenviarOperadorAsync(reiniciado, primeiro);
            var link = correio.Mensagens.Single(mensagem => mensagem.Email == primeiro).Link;
            Assert.AreEqual("meio.example.test", link.Host);
            Assert.AreEqual("/identidade/ativar-operador", link.AbsolutePath);

            const string rotaCadastroPublico = "/identidade/confirmar";
            using var rotaIncorreta = await EnviarFormularioAsync(reiniciado,
                rotaCadastroPublico + link.Query, rotaCadastroPublico, ExtrairCamposLink(link));
            StringAssert.Contains(WebUtility.HtmlDecode(await rotaIncorreta.Content.ReadAsStringAsync()), "inválido ou expirou");
            Assert.IsFalse((await LerOperadoresAsync(fabrica, primeiro)).Single().EmailConfirmed);

            using var prazoExpirado = CriarApiOperadores(conexao, pasta, "Production", primeiro, correio,
                prazoToken: TimeSpan.FromSeconds(-1));
            using var navegadorExpirado = CriarNavegador(prazoExpirado);
            using var expirado = await EnviarAtivacaoOperadorAsync(navegadorExpirado, link, Senha);
            StringAssert.Contains(WebUtility.HtmlDecode(await expirado.Content.ReadAsStringAsync()), "link é inválido ou expirou");
            Assert.IsFalse((await LerOperadoresAsync(fabrica, primeiro)).Single().EmailConfirmed);

            using var senhaInvalida = await EnviarAtivacaoOperadorAsync(reiniciado, link, "senha-sem-diversidade");
            StringAssert.Contains(WebUtility.HtmlDecode(await senhaInvalida.Content.ReadAsStringAsync()), "senha não atende");
            Assert.IsFalse((await LerOperadoresAsync(fabrica, primeiro)).Single().EmailConfirmed);

            using var ativado = await EnviarAtivacaoOperadorAsync(reiniciado, link, NovaSenha);
            StringAssert.Contains(WebUtility.HtmlDecode(await ativado.Content.ReadAsStringAsync()), "Conta de operador ativada");
            using var repetido = await EnviarAtivacaoOperadorAsync(reiniciado, link, Senha);
            StringAssert.Contains(WebUtility.HtmlDecode(await repetido.Content.ReadAsStringAsync()), "link é inválido ou expirou");
            await EntrarAsync(reiniciado, primeiro, NovaSenha);
            await ConfirmarTermosOperadorAsync(reiniciado);
        }
        finally
        {
            await LimparPermissoesDeTesteAsync(conexao, pasta, primeiro);
            pasta.Delete(recursive: true);
        }
    }

    [TestMethod]
    public async Task ConflitoComTitularOuContaDesativadaPreservaContas()
    {
        var conexao = ConexaoOperadores();
        var titular = EmailOperadorTeste();
        var operador = EmailOperadorTeste();
        var pasta = Directory.CreateTempSubdirectory("meio-operadores-conflito-");
        try
        {
            using (var semOperadores = CriarApi(conexao, pasta.FullName))
            using (var navegador = CriarNavegador(semOperadores))
            using (var cadastro = await EnviarFormularioAsync(navegador, "/identidade/cadastrar",
                "/identidade/cadastrar", new()
                {
                    ["nome"] = "Titular existente",
                    ["email"] = titular,
                    ["senha"] = Senha
                }))
            {
                Assert.AreEqual(HttpStatusCode.OK, cadastro.StatusCode);
            }

            var correio = new CorreioOperadoresProva();
            using (var comConflito = CriarApiOperadores(conexao, pasta, "Development", titular, correio))
            {
                var contas = await LerOperadoresAsync(comConflito, titular, operador);
                Assert.IsFalse(contas.Single(item => item.Email == titular).Perfil!.OperadorMei);
                Assert.HasCount(1, contas);
                Assert.IsFalse(contas[0].Perfil!.EhAdm);
            }

            using (var criado = CriarApiOperadores(conexao, pasta, "Development", operador, correio))
            {
                Assert.IsTrue((await LerOperadoresAsync(criado, operador)).Single().Perfil!.EhAdm);
                await using var escopo = criado.Services.CreateAsyncScope();
                var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
                await banco.Set<Usuario>().Where(item => item.Email == operador)
                    .ExecuteUpdateAsync(atualizar => atualizar.SetProperty(item => item.DesativadoEm, DateTimeOffset.UtcNow));
            }

            using var outra = CriarApiOperadores(conexao, pasta, "Development", operador, correio);
            var depois = await LerOperadoresAsync(outra, operador);
            Assert.IsNotNull(depois.Single(item => item.Email == operador).Perfil!.DesativadoEm);
        }
        finally
        {
            await LimparPermissoesDeTesteAsync(conexao, pasta, operador);
            pasta.Delete(recursive: true);
        }
    }

    [TestMethod]
    public async Task AdministracaoProtegeAcessoAtivaPorEmailEImpedePerdaConcorrenteDoUltimoAdministrador()
    {
        var conexao = ConexaoOperadores();
        var emailInicial = EmailOperadorTeste();
        var emailSuporte = EmailOperadorTeste();
        var emailAdministrador = EmailOperadorTeste();
        var pasta = Directory.CreateTempSubdirectory("meio-gestao-operadores-");
        try
        {
            const string rota = "/api/operacao/mei/usuarios-internos";
            const string regras = "/api/operacao/mei/regras-painel";
            var correio = new CorreioOperadoresProva();
            using var fabrica = CriarApiOperadores(conexao, pasta, "Development", emailInicial, correio);
            using var administrador = CriarNavegador(fabrica);
            using var suporte = CriarNavegador(fabrica);
            using var administradorNovo = CriarNavegador(fabrica);

            await EntrarAsync(administrador, emailInicial, Senha);
            await ConfirmarTermosOperadorAsync(administrador);
            var inicial = (await LerOperadoresAsync(fabrica, emailInicial)).Single();
            using var acessoARegras = await administrador.GetAsync(regras);
            Assert.AreEqual(HttpStatusCode.OK, acessoARegras.StatusCode);

            var normal = await CadastrarPelaTelaAsync(administrador, emailSuporte, ehAdm: false);
            var substituto = await CadastrarPelaTelaAsync(administrador, emailAdministrador, ehAdm: true);
            CollectionAssert.AreEquivalent(new[] { emailSuporte, emailAdministrador }, correio.Tentativas.ToArray());
            Assert.IsNull(substituto.EmailConfirmadoEm);

            using var conflito = await administrador.PostAsJsonAsync(rota, new
            {
                nome = "Conta duplicada",
                email = emailSuporte,
                ehAdm = true
            });
            Assert.AreEqual(HttpStatusCode.Conflict, conflito.StatusCode);

            using var manterUltimo = await administrador.DeleteAsync($"{rota}/{inicial.Id}");
            Assert.AreEqual(HttpStatusCode.Conflict, manterUltimo.StatusCode);
            using var manterPermissao = await administrador.PatchAsJsonAsync($"{rota}/{inicial.Id}",
                new
                {
                    nome = "Inicial",
                    ehAdm = false
                });
            Assert.AreEqual(HttpStatusCode.Conflict, manterPermissao.StatusCode);

            foreach (var (navegador, email) in new[] { (suporte, emailSuporte), (administradorNovo, emailAdministrador) })
            {
                var link = correio.Mensagens.Single(mensagem => mensagem.Email == email).Link;
                using var ativado = await EnviarAtivacaoOperadorAsync(navegador, link, NovaSenha);
                StringAssert.Contains(WebUtility.HtmlDecode(await ativado.Content.ReadAsStringAsync()),
                    "Conta de operador ativada");
                await EntrarAsync(navegador, email, NovaSenha);
                await ConfirmarTermosOperadorAsync(navegador);
            }

            using var listaProibida = await suporte.GetAsync(rota);
            using var regrasProibidas = await suporte.GetAsync(regras);
            using var edicaoProibida = await suporte.PatchAsJsonAsync($"{rota}/{normal.Id}",
                new
                {
                    nome = "Nome indevido",
                    ehAdm = true
                });
            Assert.AreEqual(HttpStatusCode.Forbidden, listaProibida.StatusCode);
            Assert.AreEqual(HttpStatusCode.Forbidden, regrasProibidas.StatusCode);
            Assert.AreEqual(HttpStatusCode.Forbidden, edicaoProibida.StatusCode);

            using var promover = await administrador.PatchAsJsonAsync($"{rota}/{normal.Id}",
                new
                {
                    nome = "Suporte atualizado",
                    email = EmailOperadorTeste(),
                    ehAdm = true
                });
            Assert.AreEqual(HttpStatusCode.NoContent, promover.StatusCode);
            using var regrasLiberadas = await suporte.GetAsync(regras);
            Assert.AreEqual(HttpStatusCode.OK, regrasLiberadas.StatusCode);
            var atualizado = await administrador.GetFromJsonAsync<UsuarioInternoPainelDto>($"{rota}/{normal.Id}");
            Assert.AreEqual("Suporte atualizado", atualizado!.Nome);
            Assert.AreEqual(emailSuporte, atualizado.Email);

            using var inativado = await administrador.DeleteAsync($"{rota}/{normal.Id}");
            Assert.AreEqual(HttpStatusCode.NoContent, inativado.StatusCode);
            using var sessaoRevogada = await suporte.GetAsync(regras);
            Assert.AreEqual(HttpStatusCode.Unauthorized, sessaoRevogada.StatusCode);
            var historico = await administrador.GetFromJsonAsync<UsuarioInternoPainelDto>($"{rota}/{normal.Id}");
            Assert.IsNotNull(historico!.DesativadoEm);

            var resultados = await Task.WhenAll(
                administrador.PatchAsJsonAsync($"{rota}/{inicial.Id}", new
                {
                    nome = "Inicial",
                    ehAdm = false
                }),
                administradorNovo.DeleteAsync($"{rota}/{substituto.Id}"));
            using var primeiraResposta = resultados[0];
            using var segundaResposta = resultados[1];
            CollectionAssert.AreEquivalent(new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict },
                resultados.Select(item => item.StatusCode).ToArray());

            var perfis = await LerOperadoresAsync(fabrica, emailInicial, emailAdministrador);
            Assert.AreEqual(1, perfis.Count(item => item.Perfil is { EhAdm: true, DesativadoEm: null }));
        }
        finally
        {
            await LimparPermissoesDeTesteAsync(conexao, pasta, emailInicial, emailSuporte, emailAdministrador);
            pasta.Delete(recursive: true);
        }
    }

    private static async Task<UsuarioInternoPainelDto> CadastrarPelaTelaAsync(
        HttpClient navegador, string email, bool ehAdm)
    {
        using var cadastro = await navegador.PostAsJsonAsync("/api/operacao/mei/usuarios-internos",
            new
            {
                nome = "Operador de prova",
                email,
                ehAdm
            });
        Assert.AreEqual(HttpStatusCode.Created, cadastro.StatusCode);
        var criado = (await cadastro.Content.ReadFromJsonAsync<UsuarioInternoPainelDto>())!;
        Assert.AreEqual($"/api/operacao/mei/usuarios-internos/{criado.Id}", cadastro.Headers.Location?.OriginalString);
        return criado;
    }

    private static async Task LimparPermissoesDeTesteAsync(string conexao, DirectoryInfo pasta, params string[] emails)
    {
        using var fabrica = CriarApi(conexao, pasta.FullName);
        await using var escopo = fabrica.Services.CreateAsyncScope();
        var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
        await banco.Set<Usuario>().Where(item => emails.Contains(item.Email) && item.EhAdm)
            .ExecuteUpdateAsync(alterar => alterar.SetProperty(item => item.EhAdm, false));
    }

    private static string ConexaoOperadores()
    {
        var conexao = Environment.GetEnvironmentVariable("MEIO_TESTE_IDENTIDADE_MYSQL");
        if (string.IsNullOrWhiteSpace(conexao))
        {
            Assert.Inconclusive("Configure uma base MySQL migrada e descartável para o teste dos operadores iniciais.");
        }

        return conexao!;
    }

    private static string EmailOperadorTeste() => $"{Guid.NewGuid():N}@example.test";

    private static WebApplicationFactory<Program> CriarApiOperadores(
        string conexao, DirectoryInfo pasta, string ambiente, string primeiro,
        CorreioOperadoresProva correio, bool habilitar = true, TimeSpan? prazoToken = null)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(construtor =>
        {
            construtor.UseEnvironment(ambiente);
            construtor.ConfigureAppConfiguration((_, configuracao) => configuracao.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = conexao,
                    ["Migracoes:AplicarNoInicio"] = "false",
                    ["Cadastro:VersaoTermos"] = "teste",
                    ["Cadastro:EnderecoTermos"] = "https://meio.example.test/termos",
                    ["Identidade:OrigemPublica"] = "https://meio.example.test",
                    ["Identidade:ChaveAssinatura"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                    ["Sessao:DiretorioChaves"] = Path.Combine(pasta.FullName, "chaves"),
                    ["Correio:UsarCaixaLocal"] = "false",
                    ["Correio:Remetente"] = "meio@example.test",
                    ["Correio:Servidor"] = "smtp.example.test",
                    ["Correio:UsarStartTls"] = "true",
                    ["SegurancaApi:RequisicoesLoginPorMinuto"] = "120",
                    ["OperadoresIniciais:Habilitado"] = habilitar.ToString(),
                    ["OperadoresIniciais:Administrador:Nome"] = "Administrador inicial",
                    ["OperadoresIniciais:Administrador:Email"] = primeiro,
                    ["OperadoresIniciais:SenhaDesenvolvimento"] = Senha
                }));
            construtor.ConfigureTestServices(servicos =>
            {
                servicos.RemoveAll<ICorreioIdentidade>();
                servicos.AddSingleton<ICorreioIdentidade>(correio);
                if (prazoToken.HasValue)
                {
                    servicos.PostConfigure<DataProtectionTokenProviderOptions>(
                        opcoes => opcoes.TokenLifespan = prazoToken.Value);
                }
            });
        });
    }

    private static async Task<ContaIdentidade[]> LerOperadoresAsync(WebApplicationFactory<Program> fabrica, params string[] emails)
    {
        await using var escopo = fabrica.Services.CreateAsyncScope();
        var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
        return await banco.Set<ContaIdentidade>().Include(item => item.Perfil)
            .AsNoTracking().Where(item => emails.Contains(item.Email!)).ToArrayAsync();
    }

    private static async Task ConfirmarTermosOperadorAsync(HttpClient navegador)
    {
        using var termos = await EscreverApiAsync(navegador, "/api/acesso/termos", new()
        {
            ["versao"] = "teste",
            ["aceitou"] = "sim"
        });
        Assert.AreEqual(HttpStatusCode.SeeOther, termos.StatusCode);
        using var operacao = await navegador.GetAsync("/api/operacao/mei/solicitacoes");
        Assert.AreEqual(HttpStatusCode.OK, operacao.StatusCode);
    }

    private static async Task ReenviarOperadorAsync(HttpClient navegador, string email)
    {
        const string rota = "/identidade/reenviar-confirmacao";
        using var reenvio = await EnviarFormularioAsync(navegador, rota, rota, new()
        {
            ["email"] = email
        });
        Assert.AreEqual(HttpStatusCode.OK, reenvio.StatusCode);
    }

    private static Task<HttpResponseMessage> EnviarAtivacaoOperadorAsync(HttpClient navegador, Uri link, string senha)
    {
        var campos = ExtrairCamposLink(link);
        campos["senha"] = senha;
        return EnviarFormularioAsync(navegador, link.PathAndQuery, link.AbsolutePath, campos);
    }

    private sealed class CorreioOperadoresProva(string? falhaInicial = null) : ICorreioIdentidade
    {
        private int falhou;

        public bool UsaCaixaLocal => false;
        public bool UsaSmtpLocal => false;
        public ConcurrentQueue<string> Tentativas { get; } = new();
        public ConcurrentQueue<(string Email, Uri Link)> Mensagens { get; } = new();

        public Task EnviarAsync(string destinatario, string assunto, string destino, CancellationToken cancelamento)
        {
            Tentativas.Enqueue(destinatario);
            if (destinatario != falhaInicial || Interlocked.Exchange(ref falhou, 1) == 1)
            {
                Mensagens.Enqueue((destinatario, new Uri(destino)));
            }

            return Task.CompletedTask;
        }
    }
}
