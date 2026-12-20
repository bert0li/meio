using System.Security.Claims;
using Meio.Api.Middleware;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Acesso;
using Meio.Api.Servicos.Entrada;
using Meio.Application.Dtos.Mei;
using Meio.Domain.Entidade;
using Meio.Application.Servicos.Regras;
using Meio.Domain.Regras;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Rotas.Mei;

internal static class RotasPainelMei
{
    private const int TamanhoPagina = 20;

    public static void MapearPainelMei(this WebApplication aplicacao)
    {
        var titular = aplicacao.MapGroup("/api/mei/empresas/{empresaId:guid}")
            .RequireAuthorization(AutenticacaoMeio.PoliticaTitular)
            .AddEndpointFilter<FiltroEmpresaMei>().WithTags("Painel do titular");
        aplicacao.MapPost("/api/mei/encaminhamentos", PedirEncaminhamentoAsync)
            .RequireAuthorization(AutenticacaoMeio.PoliticaTitular)
            .WithTags("Cadastro MEI");
        titular.MapGet("/painel/resumo", ConsultarResumoAsync);
        titular.MapGet("/painel/faturamento-mensal", ConsultarFaturamentoMensalAsync)
            .WithSummary("Faturamento registrado por mês, separado entre notas e demais receitas.");
        titular.MapGet("/painel/indicadores", ConsultarIndicadoresAsync)
            .WithSummary("DAS do mês, declaração anual, notas, próximo envio agendado e situação da conta.");
        titular.MapGet("/procuracoes", ListarProcuracoesAsync);
        titular.MapGet("/painel/notas", ConsultarNotasAsync);
        titular.MapGet("/painel/notas/{id:guid}/eventos", ConsultarEventosAsync);
        var preparacao = titular.MapGroup("/preparacao-nota").AddEndpointFilter<FiltroAtivacaoMei>();
        preparacao.MapGet("/tomadores", BuscarTomadoresParaNotaAsync)
            .WithSummary("Busca tomadores com CNPJ disponíveis para preparar uma nota.");
        preparacao.MapGet("/servicos", BuscarServicosParaNotaAsync)
            .WithSummary("Busca serviços disponíveis para preparar uma nota.");
        titular.MapGet("/painel/avisos", ConsultarAvisosAsync);
        MapearReceitasTitular(titular);
        titular.MapGet("/declaracoes-anuais/situacao", (Guid empresaId, ServicoDeclaracaoAnualMei servico,
            CancellationToken ct) => servico.ListarAsync(empresaId, ct))
            .WithSummary("Uma linha por ano: receita total, empregado, prazo e situação da declaração anual.");
        titular.MapPost("/declaracoes-anuais/entrega", (Guid empresaId, ClaimsPrincipal usuario,
            RegistroEntregaDeclaracaoMei dados, ServicoDeclaracaoAnualMei servico, CancellationToken ct) =>
            servico.RegistrarEntregaAsync(empresaId, IdUsuario(usuario), dados, ct))
            .WithSummary("Registra a entrega da declaração anual feita fora do Meio, com o recibo.")
            .DisableAntiforgery();
        titular.MapGet("/documentos/{id:guid}/arquivo", BaixarDocumentoAsync);
        titular.MapGet("/chamados", (Guid empresaId, ServicoChamadosMei servico, CancellationToken ct,
            int pagina = 1) => servico.ListarAsync(empresaId, pagina, ct));
        titular.MapGet("/chamados/{id:guid}", (Guid empresaId, Guid id, ServicoChamadosMei servico,
            CancellationToken ct) => servico.DetalharAsync(empresaId, id, ct));
        titular.MapPost("/chamados", (Guid empresaId, ClaimsPrincipal usuario, AbrirChamadoMei dados,
            ServicoChamadosMei servico, CancellationToken ct) => servico.AbrirAsync(empresaId, IdUsuario(usuario), dados, ct));
        titular.MapPost("/chamados/{id:guid}/mensagens", (Guid empresaId, Guid id, ClaimsPrincipal usuario,
            ResponderChamadoMei dados, ServicoChamadosMei servico, CancellationToken ct) =>
            servico.ResponderAsync(empresaId, id, IdUsuario(usuario), dados, ct));

        var operacao = aplicacao.MapGroup("/api/operacao/mei").RequireAuthorization(AutenticacaoMeio.PoliticaOperacao)
            .WithTags("Painel de operação");
        operacao.MapGet("/indicadores", async (ConsultasIndicadoresPainelMei indicadores,
                ConsultasPainelMei consultas, CancellationToken ct) =>
                TypedResults.Ok(await indicadores.OperacaoAsync(consultas, ct)))
            .WithSummary("Contadores da carteira para a visão geral da operação.");
        operacao.MapGet("/clientes", ConsultarClientesAsync);
        operacao.MapGet("/clientes/{id:guid}", ConsultarFichaAsync);
        operacao.MapGet("/das-atrasado", (ConsultasPainelMei consultas, CancellationToken ct, int pagina = 1) =>
            PaginarAsync(consultas.DasAtrasado(), pagina, ct));
        operacao.MapGet("/notas-rejeitadas", (ConsultasPainelMei consultas, CancellationToken ct, int pagina = 1) =>
            PaginarAsync(consultas.Rejeitadas(), pagina, ct));
        operacao.MapGet("/encaminhamentos", (ConsultasPainelMei consultas, CancellationToken ct, int pagina = 1) =>
            PaginarAsync(consultas.Encaminhamentos(), pagina, ct));
        operacao.MapGet("/chamados", (ServicoChamadosMei servico, CancellationToken ct, int pagina = 1) =>
            servico.ListarAsync(null, pagina, ct));
        operacao.MapGet("/chamados/{id:guid}", (Guid id, ServicoChamadosMei servico, CancellationToken ct) =>
            servico.DetalharAsync(null, id, ct));
        operacao.MapPost("/chamados/{id:guid}/mensagens", (Guid id, ClaimsPrincipal usuario,
            ResponderChamadoMei dados, ServicoChamadosMei servico, CancellationToken ct) =>
            servico.ResponderAsync(null, id, IdUsuario(usuario), dados, ct));
        operacao.MapPatch("/chamados/{id:guid}", (Guid id, ClaimsPrincipal usuario, AlterarSituacaoChamadoMei dados,
            ServicoChamadosMei servico, CancellationToken ct) => servico.AtualizarAsync(id, IdUsuario(usuario), dados, ct));

        operacao.MapGet("/permissoes-painel", (ClaimsPrincipal usuario) =>
            TypedResults.Ok(new PermissoesPainelDto(AutenticacaoMeio.PodeAdministrar(usuario))));
        operacao.MapGet("/regras-painel", (ConjuntoRegrasNegocio regras) => TypedResults.Ok(regras))
            .RequireAuthorization(AutenticacaoMeio.PoliticaAdministracao);
        MapearOperadores(operacao);
        MapearAjustesOperacao(operacao);
    }

    private static void MapearReceitasTitular(RouteGroupBuilder titular)
    {
        titular.MapGet("/receitas", (Guid empresaId, ServicoReceitasMei servico, CancellationToken ct,
                int pagina = 1) => pagina is < 1 or > 10000
                ? Task.FromResult<IResult>(TypedResults.Problem("Informe uma página válida.", statusCode: 400))
                : ListarReceitasAsync(empresaId, pagina, servico, ct))
            .WithSummary("Lançamentos de receita, da data mais recente para a mais antiga.");
        titular.MapGet("/receitas/total", async (Guid empresaId, ServicoReceitasMei servico,
                ConsultasIndicadoresPainelMei indicadores, CancellationToken ct, int? ano) =>
                TypedResults.Ok(new
                {
                    Ano = ano ?? indicadores.Hoje.Year,
                    Total = await servico.TotalDoAnoAsync(empresaId, ano ?? indicadores.Hoje.Year, ct)
                }))
            .WithSummary("Total da receita do ano, com notas, receita sem nota e faturamento anterior.");
        titular.MapPost("/receitas", (Guid empresaId, ClaimsPrincipal usuario, LancamentoReceitaMei dados,
                ServicoReceitasMei servico, CancellationToken ct) =>
                servico.IncluirAsync(empresaId, IdUsuario(usuario), dados, ct))
            .WithSummary("Lança receita sem nota ou faturamento anterior ao cadastro.");
        titular.MapPut("/receitas/{id:guid}", (Guid empresaId, Guid id, ClaimsPrincipal usuario,
                LancamentoReceitaMei dados, ServicoReceitasMei servico, CancellationToken ct) =>
                servico.EditarAsync(empresaId, IdUsuario(usuario), id, dados, ct))
            .WithSummary("Edita receita sem nota ou faturamento anterior.");
        titular.MapDelete("/receitas/{id:guid}", (Guid empresaId, Guid id, ClaimsPrincipal usuario,
                ServicoReceitasMei servico, CancellationToken ct) =>
                servico.ExcluirAsync(empresaId, IdUsuario(usuario), id, ct))
            .WithSummary("Exclui receita sem nota ou faturamento anterior.");
    }

    private static async Task<IResult> ListarReceitasAsync(Guid empresaId, int pagina, ServicoReceitasMei servico,
        CancellationToken ct) => TypedResults.Ok(await servico.ListarAsync(empresaId, pagina, ct));

    private static void MapearAjustesOperacao(RouteGroupBuilder operacao)
    {
        operacao.MapGet("/receitas-revisao", (ServicoReceitasMei servico, CancellationToken ct, int pagina = 1) =>
                PaginarAsync(servico.EmRevisao(), pagina, ct))
            .WithSummary("Lançamentos de nota emitida em mês diferente do serviço, aguardando revisão.");
        operacao.MapPost("/clientes/{empresaId:guid}/receitas/{id:guid}/revisao", (Guid empresaId, Guid id,
                ClaimsPrincipal usuario, ServicoReceitasMei servico, CancellationToken ct) =>
                servico.ConcluirRevisaoAsync(empresaId, id, IdUsuario(usuario), ct))
            .WithSummary("Registra a revisão do lançamento e encerra o aviso.");
        operacao.MapGet("/receitas-entre-anos", async (ServicoReceitasMei servico, CancellationToken ct) =>
                TypedResults.Ok(await servico.ListarEntreAnosAsync(ct)))
            .WithSummary("Lançamentos gravados com período em dois anos, para correção.");
        operacao.MapGet("/clientes/{empresaId:guid}/procuracoes", (Guid empresaId, ContextoBancoMeio banco,
                CancellationToken ct, int pagina = 1) => ListarProcuracoesAsync(empresaId, banco, ct, pagina));
        operacao.MapPost("/clientes/{empresaId:guid}/procuracoes", (Guid empresaId, ClaimsPrincipal usuario,
                RegistroProcuracaoMei dados, ServicoProcuracoesMei servico, CancellationToken ct) =>
                servico.RegistrarAsync(empresaId, IdUsuario(usuario), dados, ct))
            .WithSummary("Registra a procuração conferida pelo operador.");
        operacao.MapPost("/clientes/{empresaId:guid}/procuracoes/{id:guid}/revogacao", (Guid empresaId, Guid id,
                ClaimsPrincipal usuario, ServicoProcuracoesMei servico, CancellationToken ct) =>
                servico.RevogarAsync(empresaId, id, IdUsuario(usuario), ct))
            .WithSummary("Registra a revogação da procuração.");
        operacao.MapGet("/clientes/{empresaId:guid}/avisos", (Guid empresaId, ContextoBancoMeio banco,
                CancellationToken ct, int pagina = 1) => ConsultarAvisosAsync(empresaId, banco, ct, false, pagina));
        operacao.MapPost("/clientes/{empresaId:guid}/avisos/{id:guid}/encerramento", EncerrarAvisoAsync)
            .WithSummary("Encerra aviso que depende da operação (tomador único, transição, retificação).");
        operacao.MapPatch("/clientes/{empresaId:guid}/situacao-mei", RegistrarSituacaoMeiAsync)
            .WithSummary("Registra a data da baixa ou da saída do MEI.");
        operacao.MapGet("/carteira-alertas", async (ConsultasIndicadoresPainelMei indicadores, CancellationToken ct,
                string tipo = "limite-80") => TypedResults.Ok(await indicadores.AlertasCarteiraAsync(tipo, ct)))
            .WithSummary("Clientes de uma fila de alerta: limite-80, acima-limite, procuracoes ou declaracao.");
        operacao.MapPost("/avisos/rotina", async (RotinaAvisosMei rotina, CancellationToken ct) =>
            {
                await rotina.ExecutarAsync(ct);
                return TypedResults.NoContent();
            })
            .WithSummary("Executa agora a rotina diária de avisos.");
    }

    /// <summary>Data da baixa ou da saída do MEI registrada pelo operador.</summary>
    internal sealed record SituacaoMeiOperacao(DateOnly? DataBaixa, DateOnly? DataSaidaMei);

    private static readonly string[] AvisosEncerradosPelaOperacao =
    [
        CodigosAviso.TomadorUnicoNotaFixa, CodigosAviso.Transicao2026, CodigosAviso.DeclaracaoRetificacao,
        CodigosAviso.NotaEmMesDiferente, CodigosAviso.ContribuicaoPatronal
    ];

    private static async Task<IResult> EncerrarAvisoAsync(Guid empresaId, Guid id, ClaimsPrincipal usuario,
        ContextoBancoMeio banco, TimeProvider relogio, CancellationToken ct)
    {
        var aviso = await banco.Set<Aviso>().SingleOrDefaultAsync(item => item.EmpresaId == empresaId && item.Id == id,
            ct);
        if (aviso is null)
        {
            return TypedResults.NotFound();
        }

        if (!AvisosEncerradosPelaOperacao.Contains(aviso.Codigo))
        {
            return TypedResults.Problem("Este aviso é encerrado sozinho quando a condição deixa de existir.",
                statusCode: 409);
        }

        aviso.ResolvidoEm ??= relogio.GetUtcNow();
        banco.Add(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = IdUsuario(usuario),
            EmpresaId = empresaId,
            RegistroId = id,
            Acao = "encerrar-aviso",
            TipoRegistro = nameof(Aviso),
            Resultado = "registrado",
            OcorridoEm = relogio.GetUtcNow()
        });
        await banco.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<IResult> RegistrarSituacaoMeiAsync(Guid empresaId, SituacaoMeiOperacao dados,
        ClaimsPrincipal usuario, ContextoBancoMeio banco, TimeProvider relogio, CancellationToken ct)
    {
        var empresa = await banco.Set<Empresa>().SingleOrDefaultAsync(item => item.Id == empresaId, ct);
        if (empresa is null)
        {
            return TypedResults.NotFound();
        }

        if (dados.DataBaixa < empresa.DataAbertura || dados.DataSaidaMei < empresa.DataAbertura)
        {
            return TypedResults.Problem("A data não pode ser anterior à abertura da empresa.", statusCode: 400);
        }

        empresa.DataBaixa = dados.DataBaixa;
        empresa.DataSaidaMei = dados.DataSaidaMei;
        banco.Add(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = IdUsuario(usuario),
            EmpresaId = empresaId,
            RegistroId = empresaId,
            Acao = "registrar-situacao-mei",
            TipoRegistro = nameof(Empresa),
            Resultado = "registrado",
            OcorridoEm = relogio.GetUtcNow()
        });
        await banco.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static void MapearOperadores(RouteGroupBuilder operacao)
    {
        var usuarios = operacao.MapGroup("/usuarios-internos")
            .RequireAuthorization(AutenticacaoMeio.PoliticaAdministracao);
        usuarios.MapGet("", (ServicoOperadores servico, CancellationToken ct, int pagina = 1) =>
            servico.ListarAsync(pagina, ct))
            .WithSummary("Lista os usuários operadores.")
            .Produces<UsuarioInternoPainelDto[]>().ProducesProblem(400);
        usuarios.MapGet("/{id:guid}", (Guid id, ServicoOperadores servico, CancellationToken ct) =>
            servico.DetalharAsync(id, ct))
            .WithSummary("Consulta os dados de um operador.")
            .Produces<UsuarioInternoPainelDto>().Produces(404);
        usuarios.MapPost("", (ClaimsPrincipal autor, CadastrarOperadorDto dados, ServicoOperadores servico,
            CancellationToken ct) => servico.CadastrarAsync(IdUsuario(autor), dados, ct))
            .WithSummary("Cadastra um operador e envia o link de ativação.")
            .Produces<UsuarioInternoPainelDto>(201).ProducesProblem(400).ProducesProblem(409);
        usuarios.MapPatch("/{id:guid}", (Guid id, ClaimsPrincipal autor, EditarOperadorDto dados,
            ServicoOperadores servico, CancellationToken ct) => servico.EditarAsync(IdUsuario(autor), id, dados, ct))
            .WithSummary("Altera o nome e a permissão administrativa de um operador.")
            .Produces(204).ProducesProblem(400).Produces(404).ProducesProblem(409);
        usuarios.MapDelete("/{id:guid}", (Guid id, ClaimsPrincipal autor, ServicoOperadores servico,
            CancellationToken ct) => servico.InativarAsync(IdUsuario(autor), id, ct))
            .WithSummary("Inativa um operador e revoga suas sessões.")
            .Produces(204).Produces(404).ProducesProblem(409);
    }

    private static async Task<IResult> PedirEncaminhamentoAsync(ClaimsPrincipal usuario,
        PedirEncaminhamentoMei dados, ContextoBancoMeio banco, TimeProvider relogio, CancellationToken cancelamento)
    {
        if (!dados.AutorizaContato || dados.Motivo?.Trim().Length is not (>= 1 and <= 500))
        {
            return TypedResults.Problem("Informe o motivo e autorize o contato contábil.", statusCode: 400);
        }

        var usuarioId = IdUsuario(usuario);
        var agora = relogio.GetUtcNow();
        var motivo = dados.Motivo.Trim();
        var recente = agora.AddDays(-1);
        if (await banco.Set<Encaminhamento>().AnyAsync(item => item.UsuarioId == usuarioId
                && item.Motivo == motivo && item.RegistradoEm >= recente, cancelamento))
        {
            return TypedResults.NoContent();
        }

        banco.Add(new Encaminhamento
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Motivo = motivo,
            RegistradoEm = agora,
            AutorizadoPeloClienteEm = agora
        });
        await banco.SaveChangesAsync(cancelamento);
        return TypedResults.NoContent();
    }

    private static async Task<IResult> ConsultarResumoAsync(Guid empresaId, ConsultasPainelMei consultas,
        ConsultasIndicadoresPainelMei indicadores, ContextoBancoMeio banco, CancellationToken cancelamento)
    {
        var empresa = await banco.Set<Empresa>().AsNoTracking().SingleAsync(item => item.Id == empresaId, cancelamento);
        var ano = indicadores.Hoje.Year;
        var faturamento = await indicadores.FaturamentoAsync(empresa, ano, cancelamento);
        var avaliacao = faturamento.Avaliacao;
        var avisos = await banco.Set<Aviso>().CountAsync(item => item.EmpresaId == empresaId
            && item.ResolvidoEm == null, cancelamento);
        var servicos = await banco.Set<ServicoPrestado>().CountAsync(item => item.EmpresaId == empresaId
            && item.ArquivadoEm == null, cancelamento);
        var hoje = indicadores.Hoje;
        var procuracoes = await banco.Set<AutorizacaoFiscal>().CountAsync(item => item.EmpresaId == empresaId
            && item.RevogadaEm == null && (item.ValidaAte == null || item.ValidaAte >= hoje), cancelamento);
        var ultimas = await consultas.Notas(empresaId, SituacaoPedidoNotaFiscal.Autorizado)
            .Take(3).ToListAsync(cancelamento);
        return TypedResults.Ok(new ResumoPainelDto(ano, avaliacao.FaturamentoRegistrado, avaliacao.Limite, avisos,
            servicos, procuracoes, ultimas, avaliacao.Percentual, avaliacao.FaixaIndicativa,
            avaliacao.CoberturaCompleta, faturamento.Projecao, TextosAvisoMei.Excesso(avaliacao.Excesso)));
    }

    private static async Task<IResult> ConsultarFaturamentoMensalAsync(Guid empresaId,
        ConsultasIndicadoresPainelMei indicadores, ContextoBancoMeio banco, CancellationToken cancelamento,
        int? ano = null)
    {
        var anoConsultado = ano ?? indicadores.Hoje.Year;
        if (anoConsultado is < 2000 or > 9998)
        {
            return TypedResults.Problem("Informe um ano entre 2000 e 9998.", statusCode: 400);
        }

        var empresa = await banco.Set<Empresa>().AsNoTracking().SingleAsync(item => item.Id == empresaId, cancelamento);
        return TypedResults.Ok(await indicadores.FaturamentoMensalAsync(empresa, anoConsultado, cancelamento));
    }

    private static async Task<IResult> ConsultarIndicadoresAsync(Guid empresaId,
        ConsultasIndicadoresPainelMei indicadores, ContextoBancoMeio banco, CancellationToken cancelamento)
    {
        var empresa = await banco.Set<Empresa>().AsNoTracking().SingleAsync(item => item.Id == empresaId, cancelamento);
        return TypedResults.Ok(await indicadores.TitularAsync(empresa, cancelamento));
    }

    private static Task<IResult> ListarProcuracoesAsync(Guid empresaId, ContextoBancoMeio banco,
        CancellationToken cancelamento, int pagina = 1) =>
        PaginarAsync(banco.Set<AutorizacaoFiscal>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId)
            .OrderByDescending(item => item.ConfirmadaEm).ThenBy(item => item.Id)
            .Select(item => new ProcuracaoPainelDto(item.Finalidade, item.ConfirmadaEm, item.ValidaAte, item.RevogadaEm)),
            pagina, cancelamento);

    private static Task<IResult> ConsultarNotasAsync(Guid empresaId, ConsultasPainelMei consultas,
        CancellationToken cancelamento, int pagina = 1, SituacaoPedidoNotaFiscal? situacao = null) =>
        PaginarAsync(consultas.Notas(empresaId, situacao), pagina, cancelamento);

    private static Task<IResult> ConsultarEventosAsync(Guid empresaId, Guid id, ConsultasPainelMei consultas,
        CancellationToken cancelamento, int pagina = 1) =>
        PaginarAsync(consultas.Eventos(empresaId, id), pagina, cancelamento);

    private static Task<IResult> BuscarTomadoresParaNotaAsync(Guid empresaId, ContextoBancoMeio banco,
        CancellationToken cancelamento, string? busca = null, int pagina = 1)
    {
        var termo = busca?.Trim() ?? "";
        if (termo.Length > 100)
        {
            return Task.FromResult<IResult>(TypedResults.Problem("Digite até 100 caracteres na busca.", statusCode: 400));
        }

        var cnpj = Meio.Application.Validacoes.Mei.ValidadorCnpj.Normalizar(termo);
        var consulta = banco.Set<Tomador>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId && item.ArquivadoEm == null
                && (item.Nome.Contains(termo) || (cnpj != "" && item.Cnpj.Contains(cnpj))))
            .OrderBy(item => item.Nome).ThenBy(item => item.Id)
            .Select(item => new TomadorPreparacaoNotaDto(item.Id, item.Nome, item.Cnpj));
        return PaginarAsync(consulta, pagina, cancelamento);
    }

    private static Task<IResult> BuscarServicosParaNotaAsync(Guid empresaId, ContextoBancoMeio banco,
        CancellationToken cancelamento, string? busca = null, int pagina = 1)
    {
        var termo = busca?.Trim() ?? "";
        if (termo.Length > 100)
        {
            return Task.FromResult<IResult>(TypedResults.Problem("Digite até 100 caracteres na busca.", statusCode: 400));
        }

        var consulta = banco.Set<ServicoPrestado>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId && item.ArquivadoEm == null && item.Nome.Contains(termo))
            .OrderBy(item => item.Nome).ThenBy(item => item.Id)
            .Select(item => new ServicoMeiDto(item.Id, item.Nome, item.CodigoTributacaoNacional, item.CodigoMunicipio,
                item.ValorPadrao, item.Descricao));
        return PaginarAsync(consulta, pagina, cancelamento);
    }

    private static async Task<IResult> BaixarDocumentoAsync(Guid empresaId, Guid id, ContextoBancoMeio banco,
        IConfiguration configuracao, CancellationToken cancelamento)
    {
        var documento = await banco.Set<Documento>().AsNoTracking()
            .SingleOrDefaultAsync(item => item.EmpresaId == empresaId && item.Id == id, cancelamento);
        var raiz = configuracao["Documentos:DiretorioPrivado"];
        if (documento is null || string.IsNullOrWhiteSpace(raiz) || !Path.IsPathFullyQualified(raiz))
        {
            return TypedResults.NotFound();
        }

        var chave = documento.ChaveArmazenamento;
        if (chave is "" or "." or ".." || chave.Contains('/') || chave.Contains('\\')
            || chave.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || Path.IsPathRooted(chave))
        {
            return TypedResults.NotFound();
        }

        var pasta = new DirectoryInfo(Path.Combine(raiz, empresaId.ToString("N")));
        var arquivo = new FileInfo(Path.Combine(pasta.FullName, chave));
        if (!pasta.Exists || !arquivo.Exists || pasta.LinkTarget is not null || arquivo.LinkTarget is not null)
        {
            return TypedResults.NotFound();
        }

        try
        {
            return TypedResults.File(arquivo.OpenRead(), "application/octet-stream", Path.GetFileName(documento.NomeArquivo));
        }
        catch (FileNotFoundException)
        {
            return TypedResults.NotFound();
        }
        catch (DirectoryNotFoundException)
        {
            return TypedResults.NotFound();
        }
    }

    private static Task<IResult> ConsultarAvisosAsync(Guid empresaId, ContextoBancoMeio banco,
        CancellationToken cancelamento, bool resolvidos = false, int pagina = 1) =>
        PaginarAsync(banco.Set<Aviso>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId && (item.ResolvidoEm != null) == resolvidos)
            .OrderByDescending(item => item.GeradoEm).ThenBy(item => item.Id)
            .Select(item => new AvisoMeiDto(item.Id, item.Codigo, item.Mensagem, item.GeradoEm, item.ResolvidoEm,
                item.Gravidade, item.Atalho)),
            pagina, cancelamento);

    private static Task<IResult> ConsultarClientesAsync(ConsultasPainelMei consultas,
        CancellationToken cancelamento, string? busca = null, int pagina = 1) =>
        PaginarAsync(consultas.Clientes(busca?.Trim()), pagina, cancelamento);

    private static async Task<IResult> ConsultarFichaAsync(Guid id, ConsultasPainelMei consultas,
        ConsultasIndicadoresPainelMei indicadores, CancellationToken cancelamento)
    {
        var ficha = await consultas.FichaAsync(id, cancelamento);
        return ficha is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(await indicadores.CompletarFichaAsync(ficha, cancelamento));
    }

    private static async Task<IResult> PaginarAsync<T>(IQueryable<T> consulta, int pagina, CancellationToken cancelamento)
    {
        if (pagina is < 1 or > 10000)
        {
            return TypedResults.Problem("Informe uma página válida.", statusCode: 400);
        }

        return TypedResults.Ok(await consulta.Skip((pagina - 1) * TamanhoPagina)
            .Take(TamanhoPagina).ToListAsync(cancelamento));
    }

    private static Guid IdUsuario(ClaimsPrincipal usuario) => Guid.Parse(usuario.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private sealed record PermissoesPainelDto(bool Administracao);
}
