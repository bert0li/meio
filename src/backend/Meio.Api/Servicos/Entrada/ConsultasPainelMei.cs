using Meio.Application.Dtos.Mei;
using Meio.Domain.Entidade;
using Meio.Infrastructure.Dados;
using Microsoft.EntityFrameworkCore;

namespace Meio.Api.Servicos.Entrada;

internal sealed class ConsultasPainelMei(ContextoBancoMeio banco, TimeProvider relogio)
{
    public IQueryable<NotaPainelDto> Notas(Guid empresaId, SituacaoPedidoNotaFiscal? situacao = null)
    {
        var pedidos = banco.Set<PedidoNotaFiscal>().AsNoTracking().Where(pedido => pedido.EmpresaId == empresaId);
        if (situacao is { } estado)
        {
            pedidos = pedidos.Where(pedido => pedido.Situacao == estado);
        }

        return from pedido in pedidos
               join nota in banco.Set<NotaFiscal>() on new
               {
                   pedido.EmpresaId,
                   PedidoNotaFiscalId = pedido.Id
               }
                   equals new
                   {
                       nota.EmpresaId,
                       nota.PedidoNotaFiscalId
                   } into notas
               from nota in notas.DefaultIfEmpty()
               orderby pedido.DataPrestacao descending, pedido.Id
               select new NotaPainelDto(pedido.Id, pedido.NomeTomadorNaEmissao, pedido.DescricaoServicoNaEmissao,
                   pedido.Valor, pedido.DataPrestacao, pedido.Situacao, pedido.SolicitadoEm,
                   nota == null ? null : nota.Numero, nota == null ? null : nota.ChaveAcesso,
                   nota == null ? null : nota.DocumentoPdfId, nota == null ? null : nota.DocumentoXmlId,
                   pedido.Simulada, pedido.DataPrestacaoCorrigida, nota == null ? null : nota.AutorizadaEm,
                   nota == null ? null : nota.CanceladaEm, nota == null ? null : nota.MotivoCancelamento,
                   pedido.MotivoRejeicao);
    }

    public IQueryable<EventoNotaPainelDto> Eventos(Guid empresaId, Guid pedidoId) =>
        from evento in banco.Set<EventoNotaFiscal>().AsNoTracking()
        join nota in banco.Set<NotaFiscal>() on new
        {
            evento.EmpresaId,
            NotaFiscalId = evento.NotaFiscalId
        }
            equals new
            {
                nota.EmpresaId,
                NotaFiscalId = nota.Id
            }
        where evento.EmpresaId == empresaId && nota.PedidoNotaFiscalId == pedidoId
        orderby evento.RegistradoEm descending, evento.Id
        select new EventoNotaPainelDto(evento.Tipo, evento.RegistradoEm, evento.Motivo);

    public IQueryable<ClientePainelDto> Clientes(string? busca = null, Guid? empresaId = null)
    {
        var consulta = from empresa in banco.Set<Empresa>().AsNoTracking()
                       join pedido in banco.Set<SolicitacaoEmpresaMei>() on (Guid?)empresa.Id equals pedido.EmpresaId
                           into solicitacoes
                       from pedido in solicitacoes.DefaultIfEmpty()
                       join usuario in banco.Set<Usuario>() on pedido.UsuarioId equals usuario.Id into titulares
                       from usuario in titulares.DefaultIfEmpty()
                       where empresa.RegimeFiscal == RegimeFiscal.Mei
                       select new
                       {
                           Empresa = empresa,
                           Titular = usuario
                       };
        if (empresaId.HasValue)
        {
            consulta = consulta.Where(item => item.Empresa.Id == empresaId.Value);
        }

        if (!string.IsNullOrWhiteSpace(busca))
        {
            consulta = consulta.Where(item => item.Empresa.RazaoSocial.Contains(busca)
                || item.Empresa.Cnpj.Contains(busca) || (item.Titular != null && item.Titular.Email.Contains(busca)));
        }

        return consulta.OrderBy(item => item.Empresa.RazaoSocial).ThenBy(item => item.Empresa.Id)
            .Select(item => new ClientePainelDto(item.Empresa.Id, item.Empresa.Cnpj, item.Empresa.RazaoSocial,
                item.Empresa.DataAbertura, item.Titular == null ? null : item.Titular.Nome,
                item.Titular == null ? null : item.Titular.Email));
    }

    public async Task<FichaClientePainelDto?> FichaAsync(Guid empresaId, CancellationToken cancelamento)
    {
        var cliente = await Clientes(empresaId: empresaId).SingleOrDefaultAsync(cancelamento);
        if (cliente is null)
        {
            return null;
        }

        var avisos = await banco.Set<Aviso>().AsNoTracking()
            .Where(item => item.EmpresaId == empresaId && item.ResolvidoEm == null)
            .OrderByDescending(item => item.Gravidade).ThenByDescending(item => item.GeradoEm)
            .Select(item => new AvisoFichaPainelDto(item.Id, item.Codigo, item.Mensagem, item.GeradoEm, item.Gravidade))
            .ToListAsync(cancelamento);
        var procuracoes = await banco.Set<AutorizacaoFiscal>().AsNoTracking().Where(item => item.EmpresaId == empresaId)
            .OrderByDescending(item => item.ConfirmadaEm)
            .Select(item => new ProcuracaoPainelDto(item.Finalidade, item.ConfirmadaEm, item.ValidaAte, item.RevogadaEm,
                item.Id, item.ReferenciaOficial))
            .ToListAsync(cancelamento);
        var empregados = await (from pedido in banco.Set<SolicitacaoEmpresaMei>().AsNoTracking()
                                join triagem in banco.Set<Triagem>() on pedido.TriagemId equals triagem.Id
                                where pedido.EmpresaId == empresaId
                                select triagem).FirstOrDefaultAsync(cancelamento);
        var empresa = await banco.Set<Empresa>().AsNoTracking().SingleAsync(item => item.Id == empresaId, cancelamento);
        return new FichaClientePainelDto(cliente,
            await banco.Set<NotaFiscal>().CountAsync(item => item.EmpresaId == empresaId, cancelamento),
            avisos.Count,
            procuracoes.Count,
            await banco.Set<Chamado>().CountAsync(item => item.EmpresaId == empresaId, cancelamento),
            Avisos: avisos, Procuracoes: procuracoes, EmpregadosDeclarados: empregados?.DadosAvaliados.Empregados,
            DataBaixa: empresa.DataBaixa, DataSaidaMei: empresa.DataSaidaMei);
    }

    public IQueryable<DasAtrasadoPainelDto> DasAtrasado()
    {
        var hoje = DateOnly.FromDateTime(relogio.GetUtcNow().ToOffset(TimeSpan.FromHours(-3)).DateTime);
        var guias = banco.Set<GuiaDas>();
        return from guia in guias.AsNoTracking()
               join competencia in banco.Set<CompetenciaDas>() on
                   new
                   {
                       guia.EmpresaId,
                       Id = guia.CompetenciaDasId
                   } equals new
                   {
                       competencia.EmpresaId,
                       competencia.Id
                   }
               join empresa in banco.Set<Empresa>() on guia.EmpresaId equals empresa.Id
               where guia.Vencimento < hoje && !banco.Set<PagamentoDas>().Any(pagamento =>
                         pagamento.EmpresaId == guia.EmpresaId && pagamento.CompetenciaDasId == competencia.Id)
                   && guia.Id == guias.Where(outra => outra.EmpresaId == guia.EmpresaId
                         && outra.CompetenciaDasId == guia.CompetenciaDasId)
                       .OrderByDescending(outra => outra.ObtidaEm).ThenBy(outra => outra.Id)
                       .Select(outra => outra.Id).FirstOrDefault()
               orderby guia.Vencimento, guia.Id
               select new DasAtrasadoPainelDto(empresa.RazaoSocial, empresa.Cnpj, competencia.MesReferencia,
                   guia.Vencimento, guia.Valor, hoje.DayNumber - guia.Vencimento.DayNumber);
    }

    public IQueryable<RejeicaoPainelDto> Rejeitadas() =>
        from pedido in banco.Set<PedidoNotaFiscal>().AsNoTracking()
        join empresa in banco.Set<Empresa>() on pedido.EmpresaId equals empresa.Id
        where pedido.Situacao == SituacaoPedidoNotaFiscal.Rejeitado
        orderby pedido.DataPrestacao descending, pedido.Id
        select new RejeicaoPainelDto(empresa.RazaoSocial, empresa.Cnpj, pedido.NomeTomadorNaEmissao,
            pedido.DataPrestacao, pedido.Valor, pedido.MotivoRejeicao);

    public IQueryable<EncaminhamentoPainelDto> Encaminhamentos() =>
        from item in banco.Set<Encaminhamento>().AsNoTracking()
        join usuario in banco.Set<Usuario>() on item.UsuarioId equals usuario.Id
        orderby item.RegistradoEm descending, item.Id
        select new EncaminhamentoPainelDto(
            item.AutorizadoPeloClienteEm.HasValue ? usuario.Nome : "Contato não autorizado",
            item.AutorizadoPeloClienteEm.HasValue ? usuario.Email : null,
            item.Motivo, item.RegistradoEm, item.AutorizadoPeloClienteEm.HasValue);
}
