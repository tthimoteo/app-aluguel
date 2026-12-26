using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aluguel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OpcoesImovelIniciaisPorLocador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Locadores criados antes desta versão recebem os valores iniciais como opções editáveis.
            // nome_chave literal (= ToUpperInvariant no C#): upper() do Postgres depende da collation.
            migrationBuilder.Sql("""
                INSERT INTO app.opcao_imovel (id, tenant_id, cliente_id, tipo, nome, nome_chave, created_at)
                SELECT gen_random_uuid(), c.tenant_id, c.id, v.tipo, v.nome, v.nome_chave, now()
                FROM app.cliente c
                CROSS JOIN (VALUES
                    ('Finalidade', 'Loja', 'LOJA'),
                    ('Finalidade', 'Galpão', 'GALPÃO'),
                    ('Finalidade', 'Estoque', 'ESTOQUE'),
                    ('Finalidade', 'Loja + Estoque', 'LOJA + ESTOQUE'),
                    ('AreaSetor', 'Térreo', 'TÉRREO'),
                    ('AreaSetor', 'Galeria', 'GALERIA'),
                    ('AreaSetor', '1º andar', '1º ANDAR')
                ) AS v(tipo, nome, nome_chave)
                ON CONFLICT (cliente_id, tipo, nome_chave) DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Sem reversão: após a migração os valores iniciais podem ter sido editados pelo locador.
        }
    }
}
