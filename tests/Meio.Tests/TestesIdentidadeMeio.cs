using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Meio.Infrastructure.Modelos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MySql.Data.MySqlClient;

namespace Meio.Testes;

[TestClass]
public sealed partial class TestesIdentidadeMeio
{
    private const string Senha = "Minha-senha-de-teste-123!";
    private const string NovaSenha = "Outra-senha-de-teste-321!";

    [TestMethod]
    public async Task CadastroLoginRotacaoRecuperacaoERevogacaoFuncionamComBearer()
    {
        var conexao = Environment.GetEnvironmentVariable("MEIO_TESTE_IDENTIDADE_MYSQL");
        if (string.IsNullOrWhiteSpace(conexao))
        {
            Assert.Inconclusive("Configure MEIO_TESTE_IDENTIDADE_MYSQL com uma base migrada e descartável.");
        }

        var caixa = Directory.CreateTempSubdirectory("meio-identidade-");
        try
        {
            using var fabrica = CriarApi(conexao!, caixa.FullName);
            using var celular = CriarNavegador(fabrica);
            using var notebook = CriarNavegador(fabrica);
            var email = $"{Guid.NewGuid():N}@example.test";

            using var cadastro = await EnviarFormularioAsync(celular, "/identidade/cadastrar",
                "/identidade/cadastrar", new()
                {
                    ["nome"] = "Titular de teste",
                    ["email"] = email,
                    ["senha"] = Senha
                });
            Assert.AreEqual(HttpStatusCode.OK, cadastro.StatusCode);
            var telaCadastro = WebUtility.HtmlDecode(await cadastro.Content.ReadAsStringAsync());
            StringAssert.Contains(telaCadastro, "a confirmação ficará disponível na caixa local de testes");
            StringAssert.Contains(telaCadastro, "meio-correio");
            using (var escopoCadastro = fabrica.Services.CreateScope())
            {
                var bancoCadastro = escopoCadastro.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
                var contaCadastrada = await bancoCadastro.Set<ContaIdentidade>()
                    .Include(item => item.Perfil)
                    .SingleAsync(item => item.Email == email);
                Assert.IsNotNull(contaCadastrada.Perfil);
                Assert.AreEqual(contaCadastrada.Id, contaCadastrada.Perfil.Id);
                Assert.AreEqual(email, contaCadastrada.Perfil.Email);

                var falha = await Assert.ThrowsExactlyAsync<MySqlException>(() => bancoCadastro.Set<Usuario>()
                    .Where(usuario => usuario.Id == contaCadastrada.Id)
                    .ExecuteDeleteAsync());
                Assert.AreEqual(1451, falha.Number);
            }

            using var naoConfirmada = await celular.PostAsJsonAsync("/api/acesso/entrar", new
            {
                email,
                senha = Senha
            });
            Assert.AreEqual(HttpStatusCode.Unauthorized, naoConfirmada.StatusCode);
            using var reenvio = await EnviarFormularioAsync(celular, "/identidade/reenviar-confirmacao",
                "/identidade/reenviar-confirmacao", new()
                {
                    ["email"] = email
                });
            using var reenvioLimitado = await EnviarFormularioAsync(celular, "/identidade/reenviar-confirmacao",
                "/identidade/reenviar-confirmacao", new()
                {
                    ["email"] = email
                });
            using var reenvioDesconhecido = await EnviarFormularioAsync(celular, "/identidade/reenviar-confirmacao",
                "/identidade/reenviar-confirmacao", new()
                {
                    ["email"] = "inexistente@example.test"
                });
            var telaReenvio = await reenvio.Content.ReadAsStringAsync();
            Assert.AreEqual(HttpStatusCode.OK, reenvio.StatusCode);
            Assert.AreEqual(telaReenvio, await reenvioLimitado.Content.ReadAsStringAsync());
            Assert.AreEqual(telaReenvio, await reenvioDesconhecido.Content.ReadAsStringAsync());
            Assert.HasCount(2, caixa.GetFiles("*.eml"));
            var confirmacao = ObterLink(caixa, "confirmar");
            var dados = ExtrairCamposLink(confirmacao);
            using var emailConfirmado = await EnviarFormularioAsync(celular, confirmacao.PathAndQuery,
                confirmacao.AbsolutePath, dados);
            StringAssert.Contains(await emailConfirmado.Content.ReadAsStringAsync(), "E-mail confirmado.");

            var tokensCelular = await EntrarAsync(celular, email, Senha);
            var conta = await celular.GetFromJsonAsync<JsonElement>("/api/acesso/conta");
            var id = conta.GetProperty("id").GetGuid();
            using var semTermos = await celular.GetAsync("/api/mei/empresas");
            Assert.AreEqual(HttpStatusCode.Forbidden, semTermos.StatusCode);
            using var termos = await EscreverApiAsync(celular, "/api/acesso/termos",
                new()
                {
                    ["versao"] = "teste",
                    ["aceitou"] = "sim"
                });
            Assert.AreEqual(HttpStatusCode.SeeOther, termos.StatusCode);
            await using var escopo = fabrica.Services.CreateAsyncScope();
            var banco = escopo.ServiceProvider.GetRequiredService<ContextoBancoMeio>();
            var tokensNotebook = await EntrarComSessoesEncerradasAsync(notebook, banco, id, email);
            using var celularAindaAtivo = await celular.GetAsync("/api/acesso/conta");
            Assert.AreEqual(HttpStatusCode.OK, celularAindaAtivo.StatusCode);
            using var empresas = await notebook.GetAsync("/api/mei/empresas");
            Assert.AreEqual(HttpStatusCode.OK, empresas.StatusCode);

            var hashSalvo = "sha256:" + Convert.ToHexString(
                SHA256.HashData(Encoding.UTF8.GetBytes(tokensNotebook.GetProperty("refreshToken").GetString()!)));
            Assert.IsTrue(await banco.Set<SessaoAcesso>().AnyAsync(sessao =>
                sessao.UsuarioId == id && sessao.CredencialProtegida == hashSalvo));

            var renovacoes = await Task.WhenAll(
                RenovarAsync(celular, tokensNotebook), RenovarAsync(notebook, tokensNotebook));
            using var sucesso = renovacoes.Single(item => item.StatusCode == HttpStatusCode.OK);
            using var repeticao = renovacoes.Single(item => item.StatusCode == HttpStatusCode.Unauthorized);
            var girado = await sucesso.Content.ReadFromJsonAsync<JsonElement>();
            notebook.DefaultRequestHeaders.Authorization = new("Bearer", girado.GetProperty("token").GetString());
            Assert.AreNotEqual(tokensNotebook.GetProperty("refreshToken").GetString(),
                girado.GetProperty("refreshToken").GetString());

            using var semBearer = CriarNavegador(fabrica);
            using var semToken = await semBearer.PostAsync("/api/acesso/sair", null);
            Assert.AreEqual(HttpStatusCode.Unauthorized, semToken.StatusCode);
            using var saida = await celular.PostAsync("/api/acesso/sair", null);
            Assert.AreEqual(HttpStatusCode.NoContent, saida.StatusCode);
            using var revogada = await notebook.GetAsync("/api/acesso/conta");
            Assert.AreEqual(HttpStatusCode.Unauthorized, revogada.StatusCode);
            using var renovacaoRevogada = await RenovarAsync(notebook, girado);
            Assert.AreEqual(HttpStatusCode.Unauthorized, renovacaoRevogada.StatusCode);
            using var renovacaoCelular = await RenovarAsync(celular, tokensCelular);
            Assert.AreEqual(HttpStatusCode.Unauthorized, renovacaoCelular.StatusCode);

            var antesDaTroca = await EntrarAsync(notebook, email, Senha);
            using var pedido = await EnviarFormularioAsync(celular, "/identidade/recuperar",
                "/identidade/recuperar", new()
                {
                    ["email"] = email
                });
            Assert.AreEqual(HttpStatusCode.OK, pedido.StatusCode);
            var telaRecuperacao = WebUtility.HtmlDecode(await pedido.Content.ReadAsStringAsync());
            StringAssert.Contains(telaRecuperacao, "as instruções ficarão disponíveis na caixa local de testes");
            var redefinicao = ObterLink(caixa, "redefinir");
            var campos = ExtrairCamposLink(redefinicao);
            campos["senha"] = NovaSenha;
            using var senhaRedefinida = await EnviarFormularioAsync(celular, redefinicao.PathAndQuery,
                redefinicao.AbsolutePath, campos);
            StringAssert.Contains(await senhaRedefinida.Content.ReadAsStringAsync(), "Senha redefinida.");
            using var sessaoAntiga = await notebook.GetAsync("/api/acesso/conta");
            Assert.AreEqual(HttpStatusCode.Unauthorized, sessaoAntiga.StatusCode);

            using var renovacaoAposTroca = await RenovarAsync(notebook, antesDaTroca);
            Assert.AreEqual(HttpStatusCode.Unauthorized, renovacaoAposTroca.StatusCode);
            using var senhaAntiga = await celular.PostAsJsonAsync("/api/acesso/entrar", new
            {
                email,
                senha = Senha
            });
            Assert.AreEqual(HttpStatusCode.Unauthorized, senhaAntiga.StatusCode);

            await EntrarAsync(celular, email, NovaSenha);
            var reentrada = await celular.GetFromJsonAsync<JsonElement>("/api/acesso/conta");
            Assert.AreEqual(id, reentrada.GetProperty("id").GetGuid());
            await VerificarTokenInvalidoAsync(celular);
            await VerificarAcessoEmpresaAsync(celular, banco, id);
            using var alteracaoInvalida = await celular.PostAsJsonAsync("/api/acesso/alterar-senha",
                new
                {
                    senhaAtual = Senha,
                    novaSenha = Senha
                });
            Assert.AreEqual(HttpStatusCode.BadRequest, alteracaoInvalida.StatusCode);
            using var alteracao = await celular.PostAsJsonAsync("/api/acesso/alterar-senha",
                new
                {
                    senhaAtual = NovaSenha,
                    novaSenha = Senha
                });
            Assert.AreEqual(HttpStatusCode.NoContent, alteracao.StatusCode);
            using var aposAlteracao = await celular.GetAsync("/api/acesso/conta");
            Assert.AreEqual(HttpStatusCode.Unauthorized, aposAlteracao.StatusCode);
            await EntrarAsync(celular, email, Senha);
        }
        finally
        {
            caixa.Delete(recursive: true);
        }
    }

    private static async Task<JsonElement> EntrarComSessoesEncerradasAsync(
        HttpClient navegador, ContextoBancoMeio banco, Guid usuarioId, string email)
    {
        var agora = DateTimeOffset.UtcNow;
        var outroUsuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = "Outro titular de teste",
            Email = $"{Guid.NewGuid():N}@example.test",
            CriadoEm = agora
        };
        var expirada = CriarSessaoEncerrada(usuarioId, agora.AddMinutes(-1), null);
        var revogada = CriarSessaoEncerrada(usuarioId, agora.AddHours(1), agora.AddMinutes(-1));
        var sessaoOutraConta = CriarSessaoEncerrada(outroUsuario.Id, agora.AddMinutes(-1), null);
        banco.AddRange(outroUsuario, expirada, revogada, sessaoOutraConta);
        await banco.SaveChangesAsync();

        var tokens = await EntrarAsync(navegador, email, Senha);

        var ids = await banco.Set<SessaoAcesso>().Select(sessao => sessao.Id)
            .Where(id => id == expirada.Id || id == revogada.Id || id == sessaoOutraConta.Id)
            .ToListAsync();
        CollectionAssert.AreEqual(new[] { sessaoOutraConta.Id }, ids);
        return tokens;
    }

    private static SessaoAcesso CriarSessaoEncerrada(
        Guid usuarioId, DateTimeOffset expiraEm, DateTimeOffset? revogadaEm)
    {
        var ultimaAtividadeEm = expiraEm.AddHours(-1);
        return new SessaoAcesso
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            ExpiraEm = expiraEm,
            RevogadaEm = revogadaEm,
            UltimaAtividadeEm = ultimaAtividadeEm,
            TokenExpiraEm = ultimaAtividadeEm.AddMinutes(10),
            CredencialProtegida = ""
        };
    }

    private static async Task VerificarTokenInvalidoAsync(HttpClient navegador)
    {
        var token = navegador.DefaultRequestHeaders.Authorization!.Parameter!;
        var jwt = token.Split('.');
        jwt[2] = (jwt[2][0] == 'A' ? 'B' : 'A') + jwt[2][1..];
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, "/api/acesso/conta");
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", string.Join('.', jwt));
        using var resposta = await navegador.SendAsync(requisicao);
        Assert.AreEqual(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    private static async Task VerificarAcessoEmpresaAsync(
        HttpClient navegador, ContextoBancoMeio banco, Guid usuarioId)
    {
        var empresaId = Guid.NewGuid();
        banco.Add(new Empresa
        {
            Id = empresaId,
            Cnpj = "00000000E08G12",
            RazaoSocial = "Empresa de teste de autorização",
            RegimeFiscal = RegimeFiscal.Mei,
            DataAbertura = new DateOnly(2026, 1, 1),
            CriadaEm = DateTimeOffset.UtcNow
        });
        banco.Add(new VinculoEmpresa
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = empresaId,
            VinculadoEm = DateTimeOffset.UtcNow
        });
        await banco.SaveChangesAsync();

        using var outraEmpresa = await navegador.GetAsync($"/api/mei/empresas/{Guid.NewGuid()}/notas");
        Assert.AreEqual(HttpStatusCode.NotFound, outraEmpresa.StatusCode);
        var rota = $"/api/mei/empresas/{empresaId}/notas";
        using var empresaVinculada = await navegador.GetAsync(rota);
        Assert.AreEqual(HttpStatusCode.OK, empresaVinculada.StatusCode);

        await banco.Set<VinculoEmpresa>().Where(item => item.EmpresaId == empresaId && item.UsuarioId == usuarioId)
            .ExecuteUpdateAsync(item => item.SetProperty(vinculo => vinculo.RevogadoEm, DateTimeOffset.UtcNow));
        using var semVinculo = await navegador.GetAsync(rota);
        Assert.AreEqual(HttpStatusCode.NotFound, semVinculo.StatusCode);
    }

    private static WebApplicationFactory<Program> CriarApi(string conexao, string caixa)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(construtor =>
        {
            construtor.UseEnvironment("Development");
            construtor.ConfigureAppConfiguration((_, configuracao) => configuracao.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = conexao,
                    ["SegurancaApi:RequisicoesLoginPorMinuto"] = "120",
                    ["Migracoes:AplicarNoInicio"] = "false",
                    ["OperadoresIniciais:Habilitado"] = "false",
                    ["Avisos:RotinaDiaria"] = "false",
                    ["Documentos:DiretorioPrivado"] = Path.Combine(caixa, "documentos"),
                    ["Cadastro:VersaoTermos"] = "teste",
                    ["Cadastro:EnderecoTermos"] = "https://localhost:5080/acesso/termos-de-teste",
                    ["Correio:DiretorioLocal"] = caixa,
                    ["Correio:UsarCaixaLocal"] = "true"
                }));
        });
    }

    private static HttpClient CriarNavegador(WebApplicationFactory<Program> fabrica)
    {
        return fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost:5080"),
            AllowAutoRedirect = false
        });
    }

    private static async Task<JsonElement> EntrarAsync(HttpClient navegador, string email, string senha)
    {
        using var resposta = await navegador.PostAsJsonAsync("/api/acesso/entrar", new
        {
            email,
            senha
        });
        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        Assert.IsTrue(resposta.Headers.CacheControl?.NoStore);
        Assert.IsFalse(resposta.Headers.Contains("Set-Cookie"));
        var tokens = await resposta.Content.ReadFromJsonAsync<JsonElement>();
        navegador.DefaultRequestHeaders.Authorization = new("Bearer", tokens.GetProperty("token").GetString());
        return tokens;
    }

    private static Task<HttpResponseMessage> RenovarAsync(HttpClient navegador, JsonElement tokens)
    {
        return navegador.PostAsJsonAsync("/api/acesso/renovar",
            new
            {
                refreshToken = tokens.GetProperty("refreshToken").GetString()
            });
    }

    private static async Task<HttpResponseMessage> EnviarFormularioAsync(
        HttpClient navegador, string pagina, string rota, Dictionary<string, string> campos)
    {
        var html = await navegador.GetStringAsync(pagina);
        var csrf = Regex.Match(html, "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"");
        Assert.IsTrue(csrf.Success);
        campos["__RequestVerificationToken"] = WebUtility.HtmlDecode(csrf.Groups[1].Value);
        using var conteudo = new FormUrlEncodedContent(campos);
        return await navegador.PostAsync(rota, conteudo);
    }

    private static Dictionary<string, string> ExtrairCamposLink(Uri link)
    {
        return QueryHelpers.ParseQuery(link.Query).ToDictionary(item => item.Key, item => item.Value.ToString());
    }

    private static Uri ObterLink(DirectoryInfo caixa, string acao)
    {
        foreach (var arquivo in caixa.GetFiles("*.eml"))
        {
            var mensagem = File.ReadAllText(arquivo.FullName).Replace("\r\n", "\n");
            var corpo = mensagem.Split("\n\n", 2)[1];
            var texto = Encoding.UTF8.GetString(Convert.FromBase64String(corpo));
            var link = texto.Split('\n').Last(linha => linha.StartsWith("https://", StringComparison.Ordinal)).Trim();
            if (new Uri(link).AbsolutePath.EndsWith("/" + acao, StringComparison.Ordinal))
            {
                return new Uri(link);
            }
        }

        Assert.Fail($"Mensagem de {acao} ausente.");
        return null!;
    }

    private static async Task<HttpResponseMessage> EscreverApiAsync(
        HttpClient cliente, string rota, Dictionary<string, string>? formulario = null)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, rota);
        requisicao.Content = formulario is null ? null : new FormUrlEncodedContent(formulario);
        return await cliente.SendAsync(requisicao);
    }
}
