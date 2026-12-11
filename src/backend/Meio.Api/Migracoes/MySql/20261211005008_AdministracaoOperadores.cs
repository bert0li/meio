using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meio.Api.Migracoes.MySql
{
    /// <inheritdoc />
    public partial class AdministracaoOperadores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<ulong>(
                name: "ehAdm",
                table: "usuarios",
                type: "bit(1)",
                nullable: false,
                defaultValue: 0ul);

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_OperadorMei_ehAdm",
                table: "usuarios",
                columns: new[] { "OperadorMei", "ehAdm" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_usuarios_OperadorMei_ehAdm",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "ehAdm",
                table: "usuarios");
        }
    }
}
