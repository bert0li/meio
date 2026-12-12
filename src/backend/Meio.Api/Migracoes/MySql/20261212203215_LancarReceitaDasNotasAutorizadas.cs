using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meio.Api.Migracoes.MySql
{
    /// <inheritdoc />
    public partial class LancarReceitaDasNotasAutorizadas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Lança no faturamento as notas já autorizadas, pela data da prestação. Origem 0 = NotaFiscal e
            // situação 3 = Autorizado. O índice único por empresa e nota evita duplicidade.
            migrationBuilder.Sql("""
                INSERT INTO lancamentos_receita
                    (Id, EmpresaId, NotaFiscalId, Origem, Valor, InicioPeriodo, FimPeriodo, RegistradoEm)
                SELECT UUID(), nota.EmpresaId, nota.Id, 0, pedido.Valor, pedido.DataPrestacao,
                    pedido.DataPrestacao, UTC_TIMESTAMP(6)
                FROM notas_fiscais AS nota
                INNER JOIN pedidos_nota_fiscal AS pedido
                    ON pedido.EmpresaId = nota.EmpresaId AND pedido.Id = nota.PedidoNotaFiscalId
                WHERE pedido.Situacao = 3
                    AND NOT EXISTS (
                        SELECT 1 FROM lancamentos_receita AS lancamento
                        WHERE lancamento.EmpresaId = nota.EmpresaId AND lancamento.NotaFiscalId = nota.Id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM lancamentos_receita WHERE Origem = 0 AND NotaFiscalId IS NOT NULL;");
        }
    }
}
