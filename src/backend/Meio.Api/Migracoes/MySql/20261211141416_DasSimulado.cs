using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meio.Api.Migracoes.MySql
{
    /// <inheritdoc />
    public partial class DasSimulado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "eventos_das_simulado",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    MesReferencia = table.Column<DateTime>(type: "date", nullable: false),
                    Revisao = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    OcorridoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    GuiaId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Vencimento = table.Column<DateTime>(type: "date", nullable: true),
                    LimiteAcolhimento = table.Column<DateTime>(type: "date", nullable: true),
                    Valor = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eventos_das_simulado", x => x.Id);
                    table.UniqueConstraint("AK_eventos_das_simulado_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_eventos_das_simulado_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_eventos_das_simulado_EmpresaId_MesReferencia_Revisao",
                table: "eventos_das_simulado",
                columns: new[] { "EmpresaId", "MesReferencia", "Revisao" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "eventos_das_simulado");
        }
    }
}
