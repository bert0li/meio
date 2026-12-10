using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meio.Api.Migracoes.MySql
{
    /// <inheritdoc />
    public partial class AmpliarCadastrosEAtendimentoMei : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "tomadores",
                type: "varchar(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Endereco",
                table: "tomadores",
                type: "varchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Observacao",
                table: "tomadores",
                type: "varchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Telefone",
                table: "tomadores",
                type: "varchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Descricao",
                table: "servicos_prestados",
                type: "varchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "chamados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AbertoPorId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Assunto = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false),
                    AbertoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ResponsavelId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Situacao = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chamados", x => x.Id);
                    table.UniqueConstraint("AK_chamados_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_chamados_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "mensagens_chamado",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ChamadoId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AutorId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Texto = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: false),
                    EnviadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    DaEquipe = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mensagens_chamado", x => x.Id);
                    table.UniqueConstraint("AK_mensagens_chamado_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_mensagens_chamado_chamados_EmpresaId_ChamadoId",
                        columns: x => new { x.EmpresaId, x.ChamadoId },
                        principalTable: "chamados",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_mensagens_chamado_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_chamados_EmpresaId_AbertoEm",
                table: "chamados",
                columns: new[] { "EmpresaId", "AbertoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_mensagens_chamado_EmpresaId_ChamadoId",
                table: "mensagens_chamado",
                columns: new[] { "EmpresaId", "ChamadoId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mensagens_chamado");

            migrationBuilder.DropTable(
                name: "chamados");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "tomadores");

            migrationBuilder.DropColumn(
                name: "Endereco",
                table: "tomadores");

            migrationBuilder.DropColumn(
                name: "Observacao",
                table: "tomadores");

            migrationBuilder.DropColumn(
                name: "Telefone",
                table: "tomadores");

            migrationBuilder.DropColumn(
                name: "Descricao",
                table: "servicos_prestados");
        }
    }
}
