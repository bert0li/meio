using System.Security.Claims;
using AutoMapper;
using Meio.Api.Middleware;
using Meio.Api.Seguranca;
using Meio.Api.Servicos.Entrada;
using Meio.Application.Dtos.Mei;
using Meio.Application.Dtos.Simulacoes;
using Meio.Application.Interfaces.Persistencia;
using Meio.Application.Servicos.Mei;
using Meio.Domain.Entidade;

namespace Meio.Api.Rotas.Mei;

internal static class RotasMei
{
    public static void MapearMei(this WebApplication aplicacao)
    {
        var mei = aplicacao.MapGroup("/api/mei").WithTags("MEI").RequireAuthorization();
        mei.MapGet("/empresas", ListarEmpresasAsync);
        mei.MapPost("/triagens", RegistrarTriagemAsync);

        if (aplicacao.Environment.IsDevelopment()
            && aplicacao.Configuration.GetValue<bool>("Cadastro:PermitirEmpresaDeTeste"))
        {
            mei.MapPost("/empresas", CadastrarEmpresaAsync);
        }

        var empresa = mei.MapGroup("/empresas/{empresaId:guid}").AddEndpointFilter<FiltroEmpresaMei>();
        var cadastros = empresa.MapGroup("").AddEndpointFilter<FiltroAtivacaoMei>();
        cadastros.MapPost("/tomadores", CadastrarTomadorAsync);
        cadastros.MapPost("/servicos", CadastrarServicoAsync);
        cadastros.MapPatch("/tomadores/{id:guid}", EditarTomadorAsync).WithSummary("Edita um tomador.");
        cadastros.MapPatch("/servicos/{id:guid}", EditarServicoAsync).WithSummary("Edita um serviço.");
        cadastros.MapPost("/pedidos-nota", RegistrarRascunhoAsync);
        cadastros.MapPost("/agendamentos-nota", CadastrarAgendamentoAsync);
        cadastros.MapPatch("/agendamentos-nota/{id:guid}/pausa", AlterarPausaAsync);
        empresa.MapPost("/convites/{id:guid}/aceite", AceitarConviteAsync);
        empresa.MapGet("/das/{mes}", ConsultarDasAsync);

        var operacao = aplicacao.MapGroup("/api/operacao/mei")
            .RequireAuthorization(AutenticacaoMeio.PoliticaOperacao)
            .WithTags("Operação MEI");
        operacao.MapPost("/empresas", CadastrarEmpresaVerificadaAsync);
        operacao.MapPost("/empresas/{empresaId:guid}/convites", EmitirConviteAsync);

        MapearConsulta<Convite, ConviteMeiDto>(empresa, "/convites");
        MapearConsulta<Tomador, TomadorMeiDto>(cadastros, "/tomadores");
        MapearConsulta<ServicoPrestado, ServicoMeiDto>(cadastros, "/servicos");
        MapearConsulta<PedidoNotaFiscal, PedidoNotaMeiDto>(empresa, "/pedidos-nota");
        MapearConsulta<AgendamentoNotaFiscal, AgendamentoMeiDto>(empresa, "/agendamentos-nota");
        MapearConsulta<NotaFiscal, NotaMeiDto>(empresa, "/notas");
        MapearConsulta<Assinatura, AssinaturaMeiDto>(empresa, "/assinaturas");
        MapearConsulta<CobrancaAssinatura, CobrancaMeiDto>(empresa, "/cobrancas");
        MapearConsulta<Documento, DocumentoMeiDto>(empresa, "/documentos");
        MapearConsulta<Aviso, AvisoMeiDto>(empresa, "/avisos");
        MapearConsulta<LancamentoReceita, ReceitaMeiDto>(empresa, "/receitas");
        MapearConsulta<DeclaracaoAnual, DeclaracaoMeiDto>(empresa, "/declaracoes-anuais");
    }

    private static void MapearConsulta<TEntidade, TDto>(RouteGroupBuilder grupo, string rota)
        where TEntidade : class, IEntidadeDaEmpresa
        where TDto : class
    {
        grupo.MapGet(rota, async (
            Guid empresaId,
            ServicoConsultaMei<TEntidade> servico,
            IMapper mapeador,
            CancellationToken cancelamento,
            int pagina = 1,
            int tamanho = 20) =>
        {
            if (pagina is < 1 or > 10000 || tamanho is < 1 or > 100)
            {
                return Results.Problem("Confira a página e o tamanho solicitados.", statusCode: 400);
            }

            var entidades = await servico.ListarAsync(empresaId, pagina, tamanho, cancelamento);
            return Results.Ok(mapeador.Map<IReadOnlyList<TDto>>(entidades));
        }).Produces<IReadOnlyList<TDto>>();

        grupo.MapGet(rota + "/{id:guid}", async (
            Guid empresaId,
            Guid id,
            ServicoConsultaMei<TEntidade> servico,
            IMapper mapeador,
            CancellationToken cancelamento) =>
        {
            var entidade = await servico.BuscarAsync(empresaId, id, cancelamento);
            return entidade is null ? Results.NotFound() : Results.Ok(mapeador.Map<TDto>(entidade));
        }).Produces<TDto>();
    }

    private static async Task<IResult> ListarEmpresasAsync(
        ClaimsPrincipal usuario,
        ServicoCadastroMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var empresas = await servico.ListarEmpresasAsync(ObterUsuarioId(usuario), cancelamento);
        return TypedResults.Ok(mapeador.Map<IReadOnlyList<EmpresaMeiDto>>(empresas));
    }

    private static async Task<IResult> RegistrarTriagemAsync(
        ClaimsPrincipal usuario,
        RequisicaoSimulacaoElegibilidade requisicao,
        ServicoCadastroMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var dados = new Meio.Domain.Regras.DadosEmpresa(
            requisicao.DataAvaliacao,
            requisicao.DataAbertura,
            requisicao.CnpjAtivo,
            requisicao.EnquadradaComoMei,
            requisicao.EmpresariaIndividual,
            requisicao.OcupacaoPermitida,
            requisicao.AtendePessoasFisicas,
            requisicao.ParticipaDeOutraEmpresa,
            requisicao.Estabelecimentos,
            requisicao.Empregados,
            requisicao.FaturamentoProjetado);

        var triagem = await servico.RegistrarTriagemAsync(ObterUsuarioId(usuario), dados, cancelamento);
        return TypedResults.Ok(mapeador.Map<TriagemMeiDto>(triagem));
    }

    private static async Task<IResult> CadastrarEmpresaAsync(
        ClaimsPrincipal usuario,
        RequisicaoEmpresaMei requisicao,
        ServicoCadastroMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var resultado = await servico.CadastrarEmpresaAsync(
            ObterUsuarioId(usuario),
            requisicao.Cnpj,
            requisicao.RazaoSocial,
            requisicao.NomeFantasia,
            requisicao.DataAbertura,
            cancelamento);

        return Responder<Empresa, EmpresaMeiDto>(resultado, mapeador);
    }

    private static async Task<IResult> CadastrarEmpresaVerificadaAsync(
        ClaimsPrincipal usuario,
        RequisicaoEmpresaVerificadaMei requisicao,
        IRepositorioCadastro cadastro,
        ServicoCadastroMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var operadorId = ObterUsuarioId(usuario);
        if (await cadastro.BuscarUsuarioAsync(operadorId, cancelamento) is null)
        {
            return TypedResults.Forbid();
        }

        var titular = await cadastro.BuscarUsuarioAsync(requisicao.TitularId, cancelamento);
        if (titular?.EmailConfirmadoEm is null)
        {
            return TypedResults.NotFound();
        }

        if (string.IsNullOrWhiteSpace(requisicao.ReferenciaVerificacao))
        {
            return TypedResults.Problem("Informe a referência da verificação da titularidade.", statusCode: 400);
        }

        var resultado = await servico.CadastrarEmpresaAsync(
            titular.Id,
            requisicao.Cnpj,
            requisicao.RazaoSocial,
            requisicao.NomeFantasia,
            requisicao.DataAbertura,
            cancelamento,
            operadorId,
            requisicao.ReferenciaVerificacao.Trim());

        return Responder<Empresa, EmpresaMeiDto>(resultado, mapeador);
    }

    private static async Task<IResult> CadastrarTomadorAsync(
        Guid empresaId,
        ClaimsPrincipal usuario,
        RequisicaoTomadorMei requisicao,
        ServicoNotasMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var resultado = await servico.CadastrarTomadorAsync(
            empresaId,
            ObterUsuarioId(usuario),
            requisicao.Cnpj,
            requisicao.Nome,
            requisicao.CodigoMunicipio,
            cancelamento, requisicao.Email, requisicao.Telefone, requisicao.Endereco, requisicao.Observacao);

        return Responder<Tomador, TomadorMeiDto>(resultado, mapeador, "/tomadores");
    }

    private static async Task<IResult> CadastrarServicoAsync(
        Guid empresaId,
        ClaimsPrincipal usuario,
        RequisicaoServicoMei requisicao,
        ServicoNotasMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var resultado = await servico.CadastrarServicoAsync(
            empresaId,
            ObterUsuarioId(usuario),
            requisicao.Nome,
            requisicao.CodigoTributacaoNacional,
            requisicao.CodigoMunicipio,
            requisicao.ValorPadrao,
            cancelamento, requisicao.Descricao);

        return Responder<ServicoPrestado, ServicoMeiDto>(resultado, mapeador, "/servicos");
    }

    private static async Task<IResult> EditarTomadorAsync(
        Guid empresaId, Guid id, ClaimsPrincipal usuario, EdicaoTomadorMei dados,
        ServicoNotasMei servico, IMapper mapeador, CancellationToken cancelamento)
    {
        var resultado = await servico.EditarTomadorAsync(empresaId, ObterUsuarioId(usuario), id,
            dados.Nome, dados.CodigoMunicipio, cancelamento, dados.Email, dados.Telefone, dados.Endereco, dados.Observacao);
        return Responder<Tomador, TomadorMeiDto>(resultado, mapeador);
    }

    private static async Task<IResult> EditarServicoAsync(
        Guid empresaId, Guid id, ClaimsPrincipal usuario, RequisicaoServicoMei dados,
        ServicoNotasMei servico, IMapper mapeador, CancellationToken cancelamento)
    {
        var resultado = await servico.EditarServicoAsync(empresaId, ObterUsuarioId(usuario), id,
            dados.Nome, dados.CodigoTributacaoNacional, dados.CodigoMunicipio, dados.ValorPadrao, cancelamento, dados.Descricao);
        return Responder<ServicoPrestado, ServicoMeiDto>(resultado, mapeador);
    }

    private static async Task<IResult> RegistrarRascunhoAsync(
        Guid empresaId,
        ClaimsPrincipal usuario,
        RequisicaoPedidoNotaMei requisicao,
        ServicoNotasMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var dados = new DadosPedidoNota(
            requisicao.TomadorId,
            requisicao.ServicoPrestadoId,
            requisicao.Descricao,
            requisicao.Valor,
            requisicao.DataPrestacao,
            requisicao.ChaveIdempotencia);

        var resultado = await servico.RegistrarRascunhoAsync(
            empresaId,
            ObterUsuarioId(usuario),
            dados,
            cancelamento);

        return Responder<PedidoNotaFiscal, PedidoNotaMeiDto>(resultado, mapeador);
    }

    private static async Task<IResult> CadastrarAgendamentoAsync(
        Guid empresaId,
        ClaimsPrincipal usuario,
        RequisicaoAgendamentoMei requisicao,
        ServicoNotasMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var resultado = await servico.CadastrarAgendamentoAsync(
            empresaId,
            ObterUsuarioId(usuario),
            requisicao.TomadorId,
            requisicao.ServicoPrestadoId,
            requisicao.Valor,
            requisicao.DiaDoMes,
            cancelamento,
            requisicao.IdentificadorPedido);

        return Responder<AgendamentoNotaFiscal, AgendamentoMeiDto>(resultado, mapeador, "/agendamentos-nota");
    }

    private static async Task<IResult> AlterarPausaAsync(
        Guid empresaId,
        Guid id,
        ClaimsPrincipal usuario,
        RequisicaoPausaAgendamentoMei requisicao,
        ServicoNotasMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var resultado = await servico.AlterarPausaAsync(
            empresaId,
            ObterUsuarioId(usuario),
            id,
            requisicao.Pausar,
            cancelamento);

        return Responder<AgendamentoNotaFiscal, AgendamentoMeiDto>(resultado, mapeador);
    }

    private static async Task<IResult> EmitirConviteAsync(
        Guid empresaId,
        ClaimsPrincipal usuario,
        RequisicaoConviteMei requisicao,
        IRepositorioCadastro cadastro,
        ServicoConvitesMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var operadorId = ObterUsuarioId(usuario);
        if (await cadastro.BuscarUsuarioAsync(operadorId, cancelamento) is null)
        {
            return TypedResults.Forbid();
        }

        var resultado = await servico.EmitirAsync(empresaId, operadorId, requisicao.ExpiraEm, cancelamento);
        return Responder<Convite, ConviteMeiDto>(resultado, mapeador, "/convites");
    }

    private static async Task<IResult> AceitarConviteAsync(
        Guid empresaId,
        Guid id,
        ClaimsPrincipal usuario,
        ServicoAtivacaoMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        var resultado = await servico.AceitarConviteAsync(empresaId, ObterUsuarioId(usuario), id, cancelamento);
        return Responder<Convite, ConviteMeiDto>(resultado, mapeador);
    }

    private static async Task<IResult> ConsultarDasAsync(
        Guid empresaId,
        DateOnly mes,
        ServicoDasMei servico,
        IMapper mapeador,
        CancellationToken cancelamento)
    {
        if (mes.Day != 1 || mes.Year is < 2000 or > 9998)
        {
            return TypedResults.Problem("Informe o primeiro dia da competência.", statusCode: 400);
        }

        var das = await servico.ConsultarAsync(empresaId, mes, cancelamento);
        return das is null ? TypedResults.NotFound() : TypedResults.Ok(mapeador.Map<ResumoDasDto>(das));
    }

    private static IResult Responder<TEntidade, TDto>(
        ResultadoOperacao<TEntidade> resultado,
        IMapper mapeador,
        string? rota = null)
        where TEntidade : class
    {
        if (resultado.Valor is not { } entidade)
        {
            var status = resultado.Falha switch
            {
                FalhaOperacao.NaoEncontrado => 404,
                FalhaOperacao.Conflito => 409,
                FalhaOperacao.IntegracaoIndisponivel => 503,
                _ => 400
            };

            return TypedResults.Problem(resultado.Mensagem, statusCode: status);
        }

        var dto = mapeador.Map<TDto>(entidade);
        return rota is not null && entidade is IEntidadeDaEmpresa registro
            ? TypedResults.Created($"/api/mei/empresas/{registro.EmpresaId}{rota}/{registro.Id}", dto)
            : TypedResults.Ok(dto);
    }

    private static Guid ObterUsuarioId(ClaimsPrincipal usuario)
    {
        return Guid.Parse(usuario.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
