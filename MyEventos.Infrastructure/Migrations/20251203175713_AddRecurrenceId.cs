using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyEventos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurrenceId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RecurrenceId",
                table: "eventos",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_evento_recurrence",
                table: "eventos",
                column: "RecurrenceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_evento_recurrence",
                table: "eventos");

            migrationBuilder.DropColumn(
                name: "RecurrenceId",
                table: "eventos");
        }
    }
}
