using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meio.Api.Migracoes.MySql
{
    /// <inheritdoc />
    public partial class EntradaEmpresaEAtivacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "checkouts_mensais_mei",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ReferenciaAsaas = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    Endereco = table.Column<string>(type: "varchar(2048)", maxLength: 2048, nullable: true),
                    Situacao = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_checkouts_mensais_mei", x => x.Id);
                    table.UniqueConstraint("AK_checkouts_mensais_mei_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_checkouts_mensais_mei_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "solicitacoes_empresa_mei",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    TriagemId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Cnpj = table.Column<string>(type: "varchar(14)", maxLength: 14, nullable: false),
                    RazaoSocial = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    NomeFantasia = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                    DataAbertura = table.Column<DateTime>(type: "date", nullable: false),
                    Situacao = table.Column<int>(type: "int", nullable: false),
                    Motivo = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    AtualizadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_solicitacoes_empresa_mei", x => x.Id);
                    table.ForeignKey(
                        name: "FK_solicitacoes_empresa_mei_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_solicitacoes_empresa_mei_triagens_TriagemId",
                        column: x => x.TriagemId,
                        principalTable: "triagens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_solicitacoes_empresa_mei_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_checkouts_mensais_mei_EmpresaId_CriadoEm",
                table: "checkouts_mensais_mei",
                columns: new[] { "EmpresaId", "CriadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_checkouts_mensais_mei_ReferenciaAsaas",
                table: "checkouts_mensais_mei",
                column: "ReferenciaAsaas",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_solicitacoes_empresa_mei_EmpresaId",
                table: "solicitacoes_empresa_mei",
                column: "EmpresaId");

            migrationBuilder.CreateIndex(
                name: "IX_solicitacoes_empresa_mei_Situacao_AtualizadaEm",
                table: "solicitacoes_empresa_mei",
                columns: new[] { "Situacao", "AtualizadaEm" });

            migrationBuilder.CreateIndex(
                name: "IX_solicitacoes_empresa_mei_TriagemId",
                table: "solicitacoes_empresa_mei",
                column: "TriagemId");

            migrationBuilder.CreateIndex(
                name: "IX_solicitacoes_empresa_mei_UsuarioId",
                table: "solicitacoes_empresa_mei",
                column: "UsuarioId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "checkouts_mensais_mei");

            migrationBuilder.DropTable(
                name: "solicitacoes_empresa_mei");
        }
    }
}
