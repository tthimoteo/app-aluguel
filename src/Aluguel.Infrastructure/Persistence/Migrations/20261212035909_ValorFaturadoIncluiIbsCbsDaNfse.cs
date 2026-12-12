using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aluguel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ValorFaturadoIncluiIbsCbsDaNfse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Reverte o faturado sem tributos. O XML autorizado, na subida da API,
            // substitui CBS/IBS locais pelos valores da NFS-e.
            migrationBuilder.Sql("""
                UPDATE app.nota_fiscal_servico
                SET valor_faturado = valor_servico - desconto + multa + juros
                    + COALESCE(valor_cbs, 0) + COALESCE(valor_ibs, 0)
                WHERE valor_faturado = valor_servico - desconto + multa + juros
                  AND (COALESCE(valor_cbs, 0) <> 0 OR COALESCE(valor_ibs, 0) <> 0);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE app.nota_fiscal_servico
                SET valor_faturado = valor_servico - desconto + multa + juros
                WHERE valor_faturado = valor_servico - desconto + multa + juros
                    + COALESCE(valor_cbs, 0) + COALESCE(valor_ibs, 0)
                  AND (COALESCE(valor_cbs, 0) <> 0 OR COALESCE(valor_ibs, 0) <> 0);
                """);
        }
    }
}
