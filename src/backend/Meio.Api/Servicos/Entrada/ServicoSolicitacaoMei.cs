using AutoMapper;
using Meio.Application.Dtos.Mei;
using Meio.Application.Interfaces.Persistencia;
using Meio.Application.Servicos.Mei;
using Meio.Application.Validacoes.Mei;
using Meio.Domain.Entidade;
using Meio.Domain.Regras;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Entrada;

internal sealed class ServicoSolicitacaoMei(
    ContextoBancoMeio banco, ServicoCadastroMei cadastro, IUnidadeDeTrabalho unidade,
    IMapper mapeador, RegrasFiscais fiscais, ConjuntoRegrasNegocio regras, ArmazenamentoDocumentosMei armazenamento,
    TimeProvider relogio)
{
    private static readonly TimeZoneInfo FusoBrasil = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public async Task<SolicitacaoMeiDto?> ConsultarAsync(Guid usuarioId, CancellationToken cancelamento)
    {
        var pedido = await banco.Set<SolicitacaoEmpresaMei>().AsNoTracking()
            .SingleOrDefaultAsync(item => item.UsuarioId == usuarioId, cancelamento);
        return pedido is null ? null : await ProjetarAsync(pedido, cancelamento);
    }

    public async Task<IReadOnlyList<SolicitacaoMeiDto>> ListarAsync(
        int pagina, SituacaoSolicitacaoEmpresa? situacao, CancellationToken cancelamento)
    {
        var consulta = banco.Set<SolicitacaoEmpresaMei>().AsNoTracking();
        if (situacao is not null)
        {
            consulta = consulta.Where(item => item.Situacao == situacao);
        }

        var registros = await (
            from pedido in consulta
            join titular in banco.Set<Usuario>() on pedido.UsuarioId equals titular.Id
            join triagem in banco.Set<Triagem>() on pedido.TriagemId equals triagem.Id
            orderby pedido.AtualizadaEm descending, pedido.Id
            select new
            {
                Pedido = pedido,
                titular.Nome,
                Triagem = triagem
            })
            .Skip((pagina - 1) * 25)
            .Take(25)
            .ToListAsync(cancelamento);

        return registros.Select(item => Projetar(item.Pedido, item.Nome, item.Triagem)).ToList();
    }

    public async Task<IResult> EnviarAsync(Guid usuarioId, PedidoCadastroMei dados, CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow();
        var hoje = DataBrasilia(agora);
        var cnpj = ValidadorCnpj.Normalizar(dados.Cnpj);
        if (!ValidadorCnpj.EhValido(cnpj) || string.IsNullOrWhiteSpace(dados.RazaoSocial)
            || dados.DataAbertura == default || dados.DataAbertura > hoje)
        {
            return TypedResults.Problem("Confira o CNPJ, a razão social e a data de abertura.", statusCode: 400);
        }

        var erroRespostas = ConferirRespostas(dados, hoje);
        if (erroRespostas is not null)
        {
            return TypedResults.Problem(erroRespostas, statusCode: 400);
        }

        var faturadoNoAno = dados.FaturamentoMensalAno?.Sum() ?? dados.FaturamentoProjetado;

        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var titulares = await banco.Set<Usuario>().FromSqlInterpolated(
            $"SELECT * FROM usuarios WHERE Id = {usuarioId} FOR UPDATE").ToListAsync(cancelamento);
        if (titulares.SingleOrDefault() is not { EmailConfirmadoEm: not null, DesativadoEm: null } titular)
        {
            return TypedResults.Forbid();
        }

        var pedido = await banco.Set<SolicitacaoEmpresaMei>()
            .SingleOrDefaultAsync(item => item.UsuarioId == usuarioId, cancelamento);
        if (pedido is not null && pedido.Situacao != SituacaoSolicitacaoEmpresa.AjusteSolicitado
            || (await cadastro.ListarEmpresasAsync(usuarioId, cancelamento)).Count > 0)
        {
            return TypedResults.Problem("Já existe uma solicitação ou empresa vinculada à conta.", statusCode: 409);
        }

        var triagem = await cadastro.RegistrarTriagemAsync(usuarioId, new DadosEmpresa(
            hoje, dados.DataAbertura, dados.CnpjAtivo, dados.EnquadradaComoMei, dados.EmpresariaIndividual,
            dados.OcupacaoPermitida, dados.AtendePessoasFisicas, dados.ParticipaDeOutraEmpresa,
            dados.Estabelecimentos, dados.Empregados, faturadoNoAno, dados.Startup, dados.CessaoOuLocacaoMaoDeObra,
            dados.SubordinacaoClienteUnico, dados.Empregados > 0 ? dados.EmpregadosSoPisoOuMinimo : null,
            dados.DataAbertura.Year < hoje.Year ? dados.ReceitaAnoAnterior : null, dados.FaturamentoMensalAno),
            cancelamento);

        if (pedido is null)
        {
            pedido = new SolicitacaoEmpresaMei
            {
                Id = Guid.NewGuid(),
                UsuarioId = usuarioId,
                Cnpj = cnpj,
                RazaoSocial = dados.RazaoSocial.Trim()
            };
            banco.Add(pedido);
        }

        pedido.Cnpj = cnpj;
        pedido.RazaoSocial = dados.RazaoSocial.Trim();
        pedido.NomeFantasia = dados.NomeFantasia?.Trim();
        pedido.DataAbertura = dados.DataAbertura;
        pedido.TriagemId = triagem.Id;
        pedido.Situacao = SituacaoSolicitacaoEmpresa.EmAnalise;
        pedido.Motivo = null;
        pedido.AtualizadaEm = agora;
        Auditar(pedido, usuarioId, "enviar-solicitacao", agora);
        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return TypedResults.Ok(Projetar(pedido, titular.Nome, triagem));
    }

    public async Task<IResult> DecidirAsync(
        Guid operadorId, Guid solicitacaoId, DecisaoCadastroMei decisao, CancellationToken cancelamento)
    {
        var aprovar = decisao.Situacao == SituacaoSolicitacaoEmpresa.Aprovada;
        var motivo = decisao.Motivo?.Trim();
        var referencia = decisao.ReferenciaVerificacao?.Trim();
        if (aprovar ? string.IsNullOrEmpty(referencia)
            : decisao.Situacao is not (SituacaoSolicitacaoEmpresa.AjusteSolicitado or SituacaoSolicitacaoEmpresa.Recusada)
                || string.IsNullOrEmpty(motivo))
        {
            return TypedResults.Problem("Informe a decisão e a referência ou motivo correspondente.", statusCode: 400);
        }


        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var pedidos = await banco.Set<SolicitacaoEmpresaMei>().FromSqlInterpolated(
            $"SELECT * FROM solicitacoes_empresa_mei WHERE Id = {solicitacaoId} FOR UPDATE").ToListAsync(cancelamento);
        var pedido = pedidos.SingleOrDefault();
        if (pedido is null)
        {
            return TypedResults.NotFound();
        }

        if (pedido.Situacao != SituacaoSolicitacaoEmpresa.EmAnalise)
        {
            return TypedResults.Problem("A solicitação já saiu da análise.", statusCode: 409);
        }

        if (aprovar)
        {
            var triagem = await banco.Set<Triagem>().AsNoTracking().SingleAsync(
                item => item.Id == pedido.TriagemId, cancelamento);
            if (triagem.Pendencias.Count != 0)
            {
                return TypedResults.Problem("Resolva as pendências da triagem antes da aprovação.", statusCode: 409);
            }

            if (!ArmazenamentoDocumentosMei.Valido(decisao.ComprovanteInscricaoCnpj, out var comprovante)
                || !ArmazenamentoDocumentosMei.Valido(decisao.ConsultaOptante, out var optante))
            {
                return TypedResults.Problem("Anexe o comprovante de inscrição no CNPJ e a consulta de optante, em "
                    + "PDF, PNG ou JPG de até 5 MB.", statusCode: 400);
            }

            if (!armazenamento.Configurado)
            {
                return TypedResults.Problem("O armazenamento de documentos não está configurado.", statusCode: 503);
            }

            var resultado = await cadastro.CadastrarEmpresaAsync(pedido.UsuarioId, pedido.Cnpj, pedido.RazaoSocial,
                pedido.NomeFantasia, pedido.DataAbertura, cancelamento, operadorId, referencia);
            if (resultado.Valor is null)
            {
                return TypedResults.Problem(resultado.Mensagem, statusCode: 409);
            }

            pedido.EmpresaId = resultado.Valor.Id;
            LancarFaturamentoDaTriagem(resultado.Valor, triagem.DadosAvaliados, relogio.GetUtcNow());
            banco.Add(await armazenamento.GuardarAsync(resultado.Valor.Id, decisao.ComprovanteInscricaoCnpj!,
                comprovante, cancelamento));
            banco.Add(await armazenamento.GuardarAsync(resultado.Valor.Id, decisao.ConsultaOptante!, optante,
                cancelamento));
        }

        pedido.Situacao = decisao.Situacao;
        pedido.Motivo = aprovar ? null : motivo;
        pedido.AtualizadaEm = relogio.GetUtcNow();
        Auditar(pedido, operadorId, decisao.Situacao.ToString(), pedido.AtualizadaEm);
        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return TypedResults.Ok(await ProjetarAsync(pedido, cancelamento));
    }

    private async Task<SolicitacaoMeiDto> ProjetarAsync(SolicitacaoEmpresaMei pedido, CancellationToken cancelamento)
    {
        var titular = await banco.Set<Usuario>().Where(item => item.Id == pedido.UsuarioId)
            .Select(item => item.Nome).SingleAsync(cancelamento);
        var triagem = await banco.Set<Triagem>().AsNoTracking().SingleAsync(
            item => item.Id == pedido.TriagemId, cancelamento);
        return Projetar(pedido, titular, triagem);
    }

    private SolicitacaoMeiDto Projetar(SolicitacaoEmpresaMei pedido, string titular, Triagem triagem)
    {
        var dados = triagem.DadosAvaliados;
        return new(pedido.Id, pedido.EmpresaId, titular, pedido.Cnpj, pedido.RazaoSocial, pedido.NomeFantasia,
            pedido.DataAbertura, pedido.Situacao, pedido.Motivo, pedido.AtualizadaEm,
            mapeador.Map<TriagemMeiDto>(triagem),
            new PedidoCadastroMei(pedido.Cnpj, pedido.RazaoSocial, pedido.NomeFantasia, pedido.DataAbertura,
                dados.CnpjAtivo, dados.EnquadradaComoMei, dados.EmpresariaIndividual, dados.OcupacaoPermitida,
                dados.AtendePessoasFisicas, dados.ParticipaDeOutraEmpresa, dados.Estabelecimentos, dados.Empregados,
                dados.FaturamentoProjetado, dados.Startup, dados.CessaoOuLocacaoMaoDeObra,
                dados.SubordinacaoClienteUnico, dados.EmpregadosSoPisoOuMinimo, dados.ReceitaAnoAnterior,
                dados.FaturamentoMensalAno),
            Limites(dados));
    }

    /// <summary>Limites calculados para exibir ao lado das pendências no detalhe da solicitação.</summary>
    private LimitesTriagemMeiDto Limites(DadosEmpresa dados)
    {
        var ano = dados.DataAvaliacao.Year;
        var limite = fiscais.AvaliarElegibilidade(dados).LimiteFaturamento;
        var anterior = dados.DataAbertura.Year < ano
            ? fiscais.AvaliarReceitaAnoAnterior(ano, dados.DataAbertura, dados.ReceitaAnoAnterior ?? 0)
            : null;
        var transicao = ano == 2027 && dados.ReceitaAnoAnterior is { } receita2026
            ? fiscais.AvaliarTransicao2027(receita2026)?.ToString()
            : null;
        return new(ano, limite, dados.FaturamentoProjetado,
            regras.AnosFiscais.TryGetValue(ano, out var anoFiscal) ? anoFiscal.MaximoEmpregados : null,
            anterior is null ? null : ano - 1, anterior?.LimiteReferencia, transicao);
    }

    /// <summary>
    /// Respostas obrigatórias da triagem: receita do ano anterior para empresa aberta antes deste ano, faturamento
    /// mês a mês do início do ano (ou da abertura) até o mês atual e remuneração quando houver empregado.
    /// </summary>
    private static string? ConferirRespostas(PedidoCadastroMei dados, DateOnly hoje)
    {
        if (dados.DataAbertura.Year < hoje.Year && dados.ReceitaAnoAnterior is null)
        {
            return "Informe a receita bruta do ano anterior.";
        }

        if (dados.Empregados > 0 && dados.EmpregadosSoPisoOuMinimo is null)
        {
            return "Informe se cada empregado recebe só o salário mínimo ou o piso da categoria.";
        }

        if (dados.FaturamentoMensalAno is not { } meses)
        {
            return null;
        }

        var mesInicial = dados.DataAbertura.Year == hoje.Year ? dados.DataAbertura.Month : 1;
        return meses.Length != hoje.Month - mesInicial + 1 || meses.Any(valor => valor < 0 || valor > 1_000_000_000)
            ? "Informe o faturamento de cada mês, do início do ano (ou da abertura) até o mês atual."
            : null;
    }

    /// <summary>
    /// Os valores mês a mês informados na triagem entram como faturamento anterior ao cadastro depois da aprovação
    /// (itens 1.2 e 3.1). O mês do cadastro vai até a data da aprovação. A receita do ano anterior entra como valor
    /// único daquele ano.
    /// </summary>
    private void LancarFaturamentoDaTriagem(Empresa empresa, DadosEmpresa dados, DateTimeOffset agora)
    {
        var anoAnterior = dados.DataAvaliacao.Year - 1;
        if (dados.ReceitaAnoAnterior is { } receitaAnterior && dados.DataAbertura.Year <= anoAnterior)
        {
            // Valor único do ano anterior, sem divisão por mês, para a declaração anual daquele ano.
            var inicioAnterior = new DateOnly(anoAnterior, 1, 1);
            banco.Add(new LancamentoReceita
            {
                Id = Guid.NewGuid(),
                EmpresaId = empresa.Id,
                Origem = OrigemReceita.FaturamentoAnterior,
                Valor = receitaAnterior,
                InicioPeriodo = dados.DataAbertura > inicioAnterior ? dados.DataAbertura : inicioAnterior,
                FimPeriodo = new DateOnly(anoAnterior, 12, 31),
                Descricao = "Receita do ano anterior informada na triagem do cadastro",
                RegistradoEm = agora
            });
        }

        if (dados.FaturamentoMensalAno is not { Length: > 0 } meses)
        {
            return;
        }

        var cadastro = DataBrasilia(empresa.CriadaEm);
        var ano = dados.DataAvaliacao.Year;
        var mesInicial = dados.DataAbertura.Year == ano ? dados.DataAbertura.Month : 1;
        for (var indice = 0; indice < meses.Length; indice++)
        {
            var mes = new DateOnly(ano, mesInicial + indice, 1);
            var inicio = mes < dados.DataAbertura ? dados.DataAbertura : mes;
            var fim = mes.AddMonths(1).AddDays(-1);
            fim = fim > cadastro ? cadastro : fim;
            if (fim < inicio || ano != cadastro.Year)
            {
                continue;
            }

            banco.Add(new LancamentoReceita
            {
                Id = Guid.NewGuid(),
                EmpresaId = empresa.Id,
                Origem = OrigemReceita.FaturamentoAnterior,
                Valor = meses[indice],
                InicioPeriodo = inicio,
                FimPeriodo = fim,
                Descricao = "Informado na triagem do cadastro",
                RegistradoEm = agora
            });
        }
    }

    private static DateOnly DataBrasilia(DateTimeOffset instante) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instante, FusoBrasil).DateTime);

    private void Auditar(SolicitacaoEmpresaMei pedido, Guid usuarioId, string acao, DateTimeOffset agora)
    {
        unidade.RegistrarAuditoria(new RegistroAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = pedido.EmpresaId,
            RegistroId = pedido.Id,
            TipoRegistro = nameof(SolicitacaoEmpresaMei),
            Acao = acao,
            Resultado = "registrado",
            Motivo = pedido.Motivo,
            OcorridoEm = agora
        });
    }
}
