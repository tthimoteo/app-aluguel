using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aluguel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoverPlanoPersonalizadoMigrarParaPro : Migration
    {
        private static readonly Guid PersonalizadoId = new("11111111-1111-1111-1111-111111111106");
        private static readonly Guid ProId = new("11111111-1111-1111-1111-111111111105");

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Preserva overrides (plano_max_imoveis / plano_permite_nfse) ao migrar para Pro.
            migrationBuilder.Sql("""
                UPDATE app.cliente
                SET plano_id = '11111111-1111-1111-1111-111111111105'
                WHERE plano_id = '11111111-1111-1111-1111-111111111106';

                UPDATE app.assinatura
                SET plano_id = '11111111-1111-1111-1111-111111111105'
                WHERE plano_id = '11111111-1111-1111-1111-111111111106';

                UPDATE app.assinatura
                SET plano_agendado_id = '11111111-1111-1111-1111-111111111105'
                WHERE plano_agendado_id = '11111111-1111-1111-1111-111111111106';

                UPDATE app.pagamento_plano
                SET plano_destino_id = '11111111-1111-1111-1111-111111111105'
                WHERE plano_destino_id = '11111111-1111-1111-1111-111111111106';
                """);

            migrationBuilder.DeleteData(
                schema: "app",
                table: "plano",
                keyColumn: "id",
                keyValue: PersonalizadoId);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "app",
                table: "plano",
                columns: new[] { "id", "ativo", "codigo", "created_at", "max_imoveis", "max_usuarios", "nome", "permite_boleto", "permite_nfse", "trial_dias", "updated_at", "valor_mensal" },
                values: new object[] { PersonalizadoId, true, "PERSONALIZADO", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "Personalizado", false, false, 0, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null });

            // Down não reverte clientes já migrados para Pro (sem histórico do plano anterior).
            _ = ProId;
        }
    }
}
