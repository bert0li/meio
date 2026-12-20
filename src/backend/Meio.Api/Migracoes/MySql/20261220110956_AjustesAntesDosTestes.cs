using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meio.Api.Migracoes.MySql
{
    /// <inheritdoc />
    public partial class AjustesAntesDosTestes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MotivoRejeicao",
                table: "pedidos_nota_fiscal",
                type: "varchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CanceladaEm",
                table: "notas_fiscais",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CanceladaPorUsuarioId",
                table: "notas_fiscais",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoCancelamento",
                table: "notas_fiscais",
                type: "varchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataEmissaoNota",
                table: "lancamentos_receita",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Descricao",
                table: "lancamentos_receita",
                type: "varchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EstornadoEm",
                table: "lancamentos_receita",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RevisadoEm",
                table: "lancamentos_receita",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RevisaoPendente",
                table: "lancamentos_receita",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TipoCliente",
                table: "lancamentos_receita",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataBaixa",
                table: "empresas",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataSaidaMei",
                table: "empresas",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EntregueForaDoMei",
                table: "declaracoes_anuais",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Atalho",
                table: "avisos",
                type: "varchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Gravidade",
                table: "avisos",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Referencia",
                table: "avisos",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE lancamentos_receita AS lancamento
                INNER JOIN notas_fiscais AS nota
                    ON nota.EmpresaId = lancamento.EmpresaId AND nota.Id = lancamento.NotaFiscalId
                SET lancamento.DataEmissaoNota = DATE(DATE_SUB(nota.AutorizadaEm, INTERVAL 3 HOUR))
                WHERE lancamento.DataEmissaoNota IS NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_lancamentos_receita_RevisaoPendente",
                table: "lancamentos_receita",
                column: "RevisaoPendente");

            migrationBuilder.CreateIndex(
                name: "IX_avisos_EmpresaId_Codigo_Referencia",
                table: "avisos",
                columns: new[] { "EmpresaId", "Codigo", "Referencia" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_lancamentos_receita_RevisaoPendente",
                table: "lancamentos_receita");

            migrationBuilder.DropIndex(
                name: "IX_avisos_EmpresaId_Codigo_Referencia",
                table: "avisos");

            migrationBuilder.DropColumn(
                name: "MotivoRejeicao",
                table: "pedidos_nota_fiscal");

            migrationBuilder.DropColumn(
                name: "CanceladaEm",
                table: "notas_fiscais");

            migrationBuilder.DropColumn(
                name: "CanceladaPorUsuarioId",
                table: "notas_fiscais");

            migrationBuilder.DropColumn(
                name: "MotivoCancelamento",
                table: "notas_fiscais");

            migrationBuilder.DropColumn(
                name: "DataEmissaoNota",
                table: "lancamentos_receita");

            migrationBuilder.DropColumn(
                name: "Descricao",
                table: "lancamentos_receita");

            migrationBuilder.DropColumn(
                name: "EstornadoEm",
                table: "lancamentos_receita");

            migrationBuilder.DropColumn(
                name: "RevisadoEm",
                table: "lancamentos_receita");

            migrationBuilder.DropColumn(
                name: "RevisaoPendente",
                table: "lancamentos_receita");

            migrationBuilder.DropColumn(
                name: "TipoCliente",
                table: "lancamentos_receita");

            migrationBuilder.DropColumn(
                name: "DataBaixa",
                table: "empresas");

            migrationBuilder.DropColumn(
                name: "DataSaidaMei",
                table: "empresas");

            migrationBuilder.DropColumn(
                name: "EntregueForaDoMei",
                table: "declaracoes_anuais");

            migrationBuilder.DropColumn(
                name: "Atalho",
                table: "avisos");

            migrationBuilder.DropColumn(
                name: "Gravidade",
                table: "avisos");

            migrationBuilder.DropColumn(
                name: "Referencia",
                table: "avisos");
        }
    }
}
