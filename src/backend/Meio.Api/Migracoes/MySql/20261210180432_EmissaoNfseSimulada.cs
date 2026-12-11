using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meio.Api.Migracoes.MySql
{
    /// <inheritdoc />
    public partial class EmissaoNfseSimulada : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DataPrestacaoCorrigida",
                table: "pedidos_nota_fiscal",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EnvioSimuladoConfirmado",
                table: "pedidos_nota_fiscal",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Simulada",
                table: "pedidos_nota_fiscal",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Simulada",
                table: "notas_fiscais",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "DadosFiscaisSimulacao",
                table: "agendamentos_nota_fiscal",
                type: "varchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DiaPrestacao",
                table: "agendamentos_nota_fiscal",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "InicioSimulacao",
                table: "agendamentos_nota_fiscal",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReautorizacaoPendente",
                table: "agendamentos_nota_fiscal",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "RegraPrestacao",
                table: "agendamentos_nota_fiscal",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "Revisao",
                table: "agendamentos_nota_fiscal",
                type: "char(36)",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_nota_fiscal_Simulada_Situacao_SolicitadoEm",
                table: "pedidos_nota_fiscal",
                columns: new[] { "Simulada", "Situacao", "SolicitadoEm" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_pedidos_nota_fiscal_Simulada_Situacao_SolicitadoEm",
                table: "pedidos_nota_fiscal");

            migrationBuilder.DropColumn(
                name: "DataPrestacaoCorrigida",
                table: "pedidos_nota_fiscal");

            migrationBuilder.DropColumn(
                name: "EnvioSimuladoConfirmado",
                table: "pedidos_nota_fiscal");

            migrationBuilder.DropColumn(
                name: "Simulada",
                table: "pedidos_nota_fiscal");

            migrationBuilder.DropColumn(
                name: "Simulada",
                table: "notas_fiscais");

            migrationBuilder.DropColumn(
                name: "DadosFiscaisSimulacao",
                table: "agendamentos_nota_fiscal");

            migrationBuilder.DropColumn(
                name: "DiaPrestacao",
                table: "agendamentos_nota_fiscal");

            migrationBuilder.DropColumn(
                name: "InicioSimulacao",
                table: "agendamentos_nota_fiscal");

            migrationBuilder.DropColumn(
                name: "ReautorizacaoPendente",
                table: "agendamentos_nota_fiscal");

            migrationBuilder.DropColumn(
                name: "RegraPrestacao",
                table: "agendamentos_nota_fiscal");

            migrationBuilder.DropColumn(
                name: "Revisao",
                table: "agendamentos_nota_fiscal");
        }
    }
}
