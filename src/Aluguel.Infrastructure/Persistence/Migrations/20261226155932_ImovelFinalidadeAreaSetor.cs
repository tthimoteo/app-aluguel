using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aluguel.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ImovelFinalidadeAreaSetor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "area_setor",
                schema: "app",
                table: "imovel",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "finalidade",
                schema: "app",
                table: "imovel",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "opcao_imovel",
                schema: "app",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cliente_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    nome = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    nome_chave = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_opcao_imovel", x => x.id);
                    table.ForeignKey(
                        name: "fk_opcao_imovel_cliente_cliente_id",
                        column: x => x.cliente_id,
                        principalSchema: "app",
                        principalTable: "cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_opcao_imovel_cliente_id_tipo_nome_chave",
                schema: "app",
                table: "opcao_imovel",
                columns: new[] { "cliente_id", "tipo", "nome_chave" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "opcao_imovel",
                schema: "app");

            migrationBuilder.DropColumn(
                name: "area_setor",
                schema: "app",
                table: "imovel");

            migrationBuilder.DropColumn(
                name: "finalidade",
                schema: "app",
                table: "imovel");
        }
    }
}
