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
    IMapper mapeador, TimeProvider relogio)
{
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
        var hoje = DateOnly.FromDateTime(agora.UtcDateTime);
        var cnpj = ValidadorCnpj.Normalizar(dados.Cnpj);
        if (!ValidadorCnpj.EhValido(cnpj) || string.IsNullOrWhiteSpace(dados.RazaoSocial)
            || dados.DataAbertura == default || dados.DataAbertura > hoje)
        {
            return TypedResults.Problem("Confira o CNPJ, a razão social e a data de abertura.", statusCode: 400);
        }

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
            dados.Estabelecimentos, dados.Empregados, dados.FaturamentoProjetado), cancelamento);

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

            var resultado = await cadastro.CadastrarEmpresaAsync(pedido.UsuarioId, pedido.Cnpj, pedido.RazaoSocial,
                pedido.NomeFantasia, pedido.DataAbertura, cancelamento, operadorId, referencia);
            if (resultado.Valor is null)
            {
                return TypedResults.Problem(resultado.Mensagem, statusCode: 409);
            }

            pedido.EmpresaId = resultado.Valor.Id;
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
                dados.FaturamentoProjetado));
    }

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
