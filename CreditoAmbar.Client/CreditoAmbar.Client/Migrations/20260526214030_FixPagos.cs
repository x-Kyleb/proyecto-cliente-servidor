using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditoAmbar.Client.Migrations
{
   
    public partial class FixPagos : Migration
    {
      
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Retrasado",
                table: "Pagos",
                newName: "Vencido");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaPago",
                table: "Pagos",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaLimite",
                table: "Pagos",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "NumeroSemana",
                table: "Pagos",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

      
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FechaLimite",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "NumeroSemana",
                table: "Pagos");

            migrationBuilder.RenameColumn(
                name: "Vencido",
                table: "Pagos",
                newName: "Retrasado");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaPago",
                table: "Pagos",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);
        }
    }
}
