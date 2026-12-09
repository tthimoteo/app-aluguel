using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aluguel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ContratoCobrancaSemanalAuto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "cobranca_automatica",
                schema: "app",
                table: "contrato",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "emite_nfse",
                schema: "app",
                table: "contrato",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "periodicidade_cobranca",
                schema: "app",
                table: "contrato",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "Mensal");

            migrationBuilder.AddColumn<decimal>(
                name: "taxa_administrativa",
                schema: "app",
                table: "contrato",
                type: "numeric(14,2)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_contrato_cobranca_automatica",
                schema: "app",
                table: "contrato",
                columns: new[] { "cobranca_automatica", "status" },
                filter: "cobranca_automatica = true AND status = 'Ativo'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_contrato_cobranca_automatica",
                schema: "app",
                table: "contrato");

            migrationBuilder.DropColumn(
                name: "cobranca_automatica",
                schema: "app",
                table: "contrato");

            migrationBuilder.DropColumn(
                name: "emite_nfse",
                schema: "app",
                table: "contrato");

            migrationBuilder.DropColumn(
                name: "periodicidade_cobranca",
                schema: "app",
                table: "contrato");

            migrationBuilder.DropColumn(
                name: "taxa_administrativa",
                schema: "app",
                table: "contrato");
        }
    }
}
