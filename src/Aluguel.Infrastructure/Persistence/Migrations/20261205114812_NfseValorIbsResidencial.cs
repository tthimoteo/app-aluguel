using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aluguel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NfseValorIbsResidencial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "aliquota_ibs_percentual",
                schema: "app",
                table: "nota_fiscal_servico",
                type: "numeric(8,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "valor_ibs",
                schema: "app",
                table: "nota_fiscal_servico",
                type: "numeric(14,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "aliquota_ibs_percentual",
                schema: "app",
                table: "nota_fiscal_servico");

            migrationBuilder.DropColumn(
                name: "valor_ibs",
                schema: "app",
                table: "nota_fiscal_servico");
        }
    }
}
