using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MyEventos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "cargos",
                columns: new[] { "Id", "Nome" },
                values: new object[,]
                {
                    { 1, "Motorista" },
                    { 2, "Ajudante" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "cargos",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "cargos",
                keyColumn: "Id",
                keyValue: 2);
        }
    }
}
