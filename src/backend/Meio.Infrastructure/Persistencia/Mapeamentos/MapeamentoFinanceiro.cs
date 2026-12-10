using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal static class MapeamentoFinanceiro
{
    public static void Configurar(ModelBuilder modelo)
    {
        var competencia = modelo.Tabela<CompetenciaDas>("competencias_das", porEmpresa: true);
        competencia.HasIndex(item => new { item.EmpresaId, item.MesReferencia }).IsUnique();

        var guia = modelo.Tabela<GuiaDas>("guias_das", porEmpresa: true);
        guia.ReferenciaDaEmpresa<CompetenciaDas>(nameof(GuiaDas.CompetenciaDasId));
        guia.ReferenciaDaEmpresa<Documento>(nameof(GuiaDas.DocumentoId));
        guia.HasAlternateKey(item => new { item.EmpresaId, item.CompetenciaDasId, item.Id });
        guia.HasIndex(item => new { item.EmpresaId, item.IdentificadorOficial }).IsUnique();

        var pagamento = modelo.Tabela<PagamentoDas>("pagamentos_das", porEmpresa: true);
        pagamento.ReferenciaDaEmpresa<CompetenciaDas>(nameof(PagamentoDas.CompetenciaDasId));
        pagamento.HasOne<GuiaDas>().WithMany()
            .HasForeignKey(item => new { item.EmpresaId, item.CompetenciaDasId, item.GuiaDasId })
            .HasPrincipalKey(item => new { item.EmpresaId, item.CompetenciaDasId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        pagamento.HasIndex(item => new { item.EmpresaId, item.IdentificadorOficial }).IsUnique();

        var receita = modelo.Tabela<LancamentoReceita>("lancamentos_receita", porEmpresa: true);
        receita.ReferenciaDaEmpresa<NotaFiscal>(nameof(LancamentoReceita.NotaFiscalId));
        receita.HasIndex(item => new { item.EmpresaId, item.InicioPeriodo });
        receita.HasIndex(item => new { item.EmpresaId, item.NotaFiscalId }).IsUnique();

        var declaracao = modelo.Tabela<DeclaracaoAnual>("declaracoes_anuais", porEmpresa: true);
        declaracao.ReferenciaDaEmpresa<Documento>(nameof(DeclaracaoAnual.DocumentoReciboId));
        declaracao.HasIndex(item => new { item.EmpresaId, item.AnoReferencia }).IsUnique();

        var assinatura = modelo.Tabela<Assinatura>("assinaturas", porEmpresa: true);
        assinatura.HasIndex(item => item.ReferenciaProvedor).IsUnique();

        var cobranca = modelo.Tabela<CobrancaAssinatura>("cobrancas_assinatura", porEmpresa: true);
        cobranca.ReferenciaDaEmpresa<Assinatura>(nameof(CobrancaAssinatura.AssinaturaId));
        cobranca.HasIndex(item => item.ReferenciaProvedor).IsUnique();
    }
}
