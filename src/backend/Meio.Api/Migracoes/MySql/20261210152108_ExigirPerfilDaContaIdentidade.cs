using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meio.Api.Migracoes.MySql
{
    /// <inheritdoc />
    public partial class ExigirPerfilDaContaIdentidade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "FK_identidades_usuario_usuarios_Id",
                table: "identidades_usuario",
                column: "Id",
                principalTable: "usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_identidades_usuario_usuarios_Id",
                table: "identidades_usuario");
        }
    }
}
