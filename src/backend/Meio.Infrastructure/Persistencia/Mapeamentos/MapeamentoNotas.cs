using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal static class MapeamentoNotas
{
    public static void Configurar(ModelBuilder modelo)
    {
        var tomador = modelo.Tabela<Tomador>("tomadores", porEmpresa: true);
        tomador.Property(item => item.Cnpj).HasMaxLength(14);
        tomador.Property(item => item.CodigoMunicipio).HasMaxLength(7);
        tomador.HasIndex(item => new { item.EmpresaId, item.Cnpj }).IsUnique();

        var servico = modelo.Tabela<ServicoPrestado>("servicos_prestados", porEmpresa: true);
        servico.Property(item => item.CodigoMunicipio).HasMaxLength(7);
        servico.Property(item => item.CodigoTributacaoNacional).HasMaxLength(6);
        servico.HasIndex(item => new { item.EmpresaId, item.Nome });

        var agendamento = modelo.Tabela<AgendamentoNotaFiscal>("agendamentos_nota_fiscal", porEmpresa: true);
        agendamento.ReferenciaDaEmpresa<Tomador>(nameof(AgendamentoNotaFiscal.TomadorId));
        agendamento.ReferenciaDaEmpresa<ServicoPrestado>(nameof(AgendamentoNotaFiscal.ServicoPrestadoId));
        agendamento.Referencia<Usuario>(nameof(AgendamentoNotaFiscal.AutorizadoPorUsuarioId));

        var pedido = modelo.Tabela<PedidoNotaFiscal>("pedidos_nota_fiscal", porEmpresa: true);
        pedido.ReferenciaDaEmpresa<Tomador>(nameof(PedidoNotaFiscal.TomadorId));
        pedido.ReferenciaDaEmpresa<ServicoPrestado>(nameof(PedidoNotaFiscal.ServicoPrestadoId));
        pedido.ReferenciaDaEmpresa<AgendamentoNotaFiscal>(nameof(PedidoNotaFiscal.AgendamentoNotaFiscalId));
        pedido.Property(item => item.ChaveIdempotencia).HasMaxLength(100).UseCollation("utf8mb4_bin");
        pedido.Property(item => item.DescricaoServicoNaEmissao).HasMaxLength(1000);
        pedido.Property(item => item.CodigoMunicipio).HasMaxLength(7);
        pedido.Property(item => item.CodigoTributacaoNacional).HasMaxLength(6);
        pedido.Property(item => item.DocumentoTomadorNaEmissao).HasMaxLength(14);
        pedido.HasIndex(item => new { item.EmpresaId, item.ChaveIdempotencia }).IsUnique();
        pedido.HasIndex(item => new { item.EmpresaId, item.AgendamentoNotaFiscalId, item.CompetenciaAgendamento })
            .IsUnique();
        pedido.HasIndex(item => new { item.EmpresaId, item.SolicitadoEm });

        var nota = modelo.Tabela<NotaFiscal>("notas_fiscais", porEmpresa: true);
        nota.ReferenciaDaEmpresa<PedidoNotaFiscal>(nameof(NotaFiscal.PedidoNotaFiscalId));
        nota.ReferenciaDaEmpresa<Documento>(nameof(NotaFiscal.DocumentoPdfId));
        nota.ReferenciaDaEmpresa<Documento>(nameof(NotaFiscal.DocumentoXmlId));
        nota.HasIndex(item => new { item.EmpresaId, item.PedidoNotaFiscalId }).IsUnique();
        nota.HasIndex(item => item.ChaveAcesso).IsUnique();

        var evento = modelo.Tabela<EventoNotaFiscal>("eventos_nota_fiscal", porEmpresa: true);
        evento.ReferenciaDaEmpresa<NotaFiscal>(nameof(EventoNotaFiscal.NotaFiscalId));
        evento.HasIndex(item => new { item.EmpresaId, item.NotaFiscalId, item.RegistradoEm });
    }
}
