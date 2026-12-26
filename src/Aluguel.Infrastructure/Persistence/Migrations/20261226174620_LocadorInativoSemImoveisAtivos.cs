using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aluguel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LocadorInativoSemImoveisAtivos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Locadores já inativos antes desta regra: seus imóveis ativos passam a inativos.
            migrationBuilder.Sql("""
                UPDATE app.imovel i
                SET status = 'Inativo', updated_at = now()
                FROM app.cliente c
                WHERE c.id = i.cliente_id
                  AND c.status = 'Inativo'
                  AND i.status = 'Ativo'
                  AND i.deleted_at IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Sem reversão: não há como saber quais imóveis estavam ativos antes.
        }
    }
}
