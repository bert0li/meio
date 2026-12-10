using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meio.Infrastructure.Persistencia.Migracoes
{
    /// <inheritdoc />
    public partial class AutenticacaoAuth0 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "VersaoTermos",
                table: "usuarios",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(255)",
                oldMaxLength: 255);

            migrationBuilder.AlterColumn<DateTime>(
                name: "TermosAceitosEm",
                table: "usuarios",
                type: "datetime(6)",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)");

            migrationBuilder.AddColumn<string>(
                name: "EmissorIdentidade",
                table: "usuarios",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true,
                collation: "utf8mb4_bin");

            migrationBuilder.AddColumn<bool>(
                name: "OperadorMei",
                table: "usuarios",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "SessoesRevogadasEm",
                table: "usuarios",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SujeitoIdentidade",
                table: "usuarios",
                type: "varchar(255)",
                maxLength: 255,
                nullable: true,
                collation: "utf8mb4_bin");

            migrationBuilder.CreateTable(
                name: "sessoes_acesso",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ExpiraEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UltimaAtividadeEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    RevogadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    CredencialProtegida = table.Column<string>(type: "longtext", nullable: false),
                    TokenExpiraEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sessoes_acesso", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sessoes_acesso_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_EmissorIdentidade_SujeitoIdentidade",
                table: "usuarios",
                columns: new[] { "EmissorIdentidade", "SujeitoIdentidade" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sessoes_acesso_UsuarioId_RevogadaEm",
                table: "sessoes_acesso",
                columns: new[] { "UsuarioId", "RevogadaEm" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sessoes_acesso");

            migrationBuilder.DropIndex(
                name: "IX_usuarios_EmissorIdentidade_SujeitoIdentidade",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "EmissorIdentidade",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "OperadorMei",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "SessoesRevogadasEm",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "SujeitoIdentidade",
                table: "usuarios");

            migrationBuilder.AlterColumn<string>(
                name: "VersaoTermos",
                table: "usuarios",
                type: "varchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "varchar(255)",
                oldMaxLength: 255,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "TermosAceitosEm",
                table: "usuarios",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime(6)",
                oldNullable: true);
        }
    }
}
