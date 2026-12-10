using Meio.Domain.Entidade;
using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Persistencia.Mapeamentos;

internal static class MapeamentoOperacao
{
    public static void Configurar(ModelBuilder modelo)
    {
        var documento = modelo.Tabela<Documento>("documentos", porEmpresa: true);
        documento.HasIndex(item => new { item.EmpresaId, item.ChaveArmazenamento }).IsUnique();

        var aviso = modelo.Tabela<Aviso>("avisos", porEmpresa: true);
        aviso.Property(item => item.Mensagem).HasMaxLength(1000);
        aviso.HasIndex(item => new { item.EmpresaId, item.GeradoEm });

        var auditoria = modelo.Tabela<RegistroAuditoria>("registros_auditoria");
        auditoria.Referencia<Empresa>(nameof(RegistroAuditoria.EmpresaId));
        auditoria.Referencia<Usuario>(nameof(RegistroAuditoria.UsuarioId));
        auditoria.Property(item => item.Motivo).HasMaxLength(1000);
        auditoria.HasIndex(item => new { item.EmpresaId, item.OcorridoEm });

        var encaminhamento = modelo.Tabela<Encaminhamento>("encaminhamentos");
        encaminhamento.Referencia<Empresa>(nameof(Encaminhamento.EmpresaId));
        encaminhamento.Referencia<Usuario>(nameof(Encaminhamento.UsuarioId));
        encaminhamento.Referencia<Triagem>(nameof(Encaminhamento.TriagemId));
        encaminhamento.Property(item => item.Motivo).HasMaxLength(1000);
    }
}
