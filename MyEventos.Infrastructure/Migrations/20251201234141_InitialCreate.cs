using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyEventos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cargos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    ValorUnitario = table.Column<decimal>(type: "decimal(12,2)", nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cargos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "eventos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Data = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    AnoRef = table.Column<int>(type: "INTEGER", nullable: false),
                    MesRef = table.Column<int>(type: "INTEGER", nullable: false),
                    Descricao = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Hora = table.Column<string>(type: "TEXT", maxLength: 16, nullable: true),
                    Responsavel = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    ValorPrevisto = table.Column<decimal>(type: "decimal(12,2)", nullable: false, defaultValue: 0m),
                    ValorConcreto = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false, defaultValue: "planejado"),
                    Observacoes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    DataPagamento = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    ObservacoesFinanceiras = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eventos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "orcamentos_mensais",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Ano = table.Column<int>(type: "INTEGER", nullable: false),
                    Mes = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_orcamentos_mensais", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "orcamentos_mensais_cargos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OrcamentoMensalId = table.Column<int>(type: "INTEGER", nullable: false),
                    CargoId = table.Column<int>(type: "INTEGER", nullable: false),
                    QuantidadePlanejada = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    ValorUnitario = table.Column<decimal>(type: "decimal(12,2)", nullable: false, defaultValue: 0m),
                    ValorTotalPlanejado = table.Column<decimal>(type: "decimal(12,2)", nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_orcamentos_mensais_cargos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_orcamentos_mensais_cargos_cargos_CargoId",
                        column: x => x.CargoId,
                        principalTable: "cargos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_orcamentos_mensais_cargos_orcamentos_mensais_OrcamentoMensalId",
                        column: x => x.OrcamentoMensalId,
                        principalTable: "orcamentos_mensais",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cargos_Nome",
                table: "cargos",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_evento_periodo",
                table: "eventos",
                columns: new[] { "AnoRef", "MesRef" });

            migrationBuilder.CreateIndex(
                name: "IX_orcamentos_mensais_Ano_Mes",
                table: "orcamentos_mensais",
                columns: new[] { "Ano", "Mes" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_orcamentos_mensais_cargos_CargoId",
                table: "orcamentos_mensais_cargos",
                column: "CargoId");

            migrationBuilder.CreateIndex(
                name: "IX_orcamentos_mensais_cargos_OrcamentoMensalId_CargoId",
                table: "orcamentos_mensais_cargos",
                columns: new[] { "OrcamentoMensalId", "CargoId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "eventos");

            migrationBuilder.DropTable(
                name: "orcamentos_mensais_cargos");

            migrationBuilder.DropTable(
                name: "cargos");

            migrationBuilder.DropTable(
                name: "orcamentos_mensais");
        }
    }
}
