using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aluguel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlanoPersonalizadoClienteAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "plano_max_imoveis",
                schema: "app",
                table: "cliente",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "plano_permite_nfse",
                schema: "app",
                table: "cliente",
                type: "boolean",
                nullable: true);

            migrationBuilder.InsertData(
                schema: "app",
                table: "plano",
                columns: new[] { "id", "ativo", "codigo", "created_at", "max_imoveis", "max_usuarios", "nome", "permite_boleto", "permite_nfse", "trial_dias", "updated_at", "valor_mensal" },
                values: new object[] { new Guid("11111111-1111-1111-1111-111111111106"), true, "PERSONALIZADO", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "Personalizado", false, false, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "app",
                table: "plano",
                keyColumn: "id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111106"));

            migrationBuilder.DropColumn(
                name: "plano_max_imoveis",
                schema: "app",
                table: "cliente");

            migrationBuilder.DropColumn(
                name: "plano_permite_nfse",
                schema: "app",
                table: "cliente");
        }
    }
}
