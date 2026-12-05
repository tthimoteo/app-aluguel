using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aluguel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CbsResidencialTarifaSocial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "aliquota_cbs_percentual",
                schema: "app",
                table: "nota_fiscal_servico",
                type: "numeric(8,4)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "opcao_tributaria_cbs",
                schema: "app",
                table: "nota_fiscal_servico",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "valor_base_cbs",
                schema: "app",
                table: "nota_fiscal_servico",
                type: "numeric(14,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "valor_cbs",
                schema: "app",
                table: "nota_fiscal_servico",
                type: "numeric(14,2)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "contrato_id_opcao_tributaria_cbs",
                schema: "app",
                table: "imovel",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "opcao_tributaria_cbs",
                schema: "app",
                table: "imovel",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "aliquota_cbs_percentual",
                schema: "app",
                table: "nota_fiscal_servico");

            migrationBuilder.DropColumn(
                name: "opcao_tributaria_cbs",
                schema: "app",
                table: "nota_fiscal_servico");

            migrationBuilder.DropColumn(
                name: "valor_base_cbs",
                schema: "app",
                table: "nota_fiscal_servico");

            migrationBuilder.DropColumn(
                name: "valor_cbs",
                schema: "app",
                table: "nota_fiscal_servico");

            migrationBuilder.DropColumn(
                name: "contrato_id_opcao_tributaria_cbs",
                schema: "app",
                table: "imovel");

            migrationBuilder.DropColumn(
                name: "opcao_tributaria_cbs",
                schema: "app",
                table: "imovel");
        }
    }
}
