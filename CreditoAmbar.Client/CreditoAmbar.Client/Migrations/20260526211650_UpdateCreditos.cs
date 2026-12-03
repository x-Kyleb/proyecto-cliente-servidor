using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditoAmbar.Client.Migrations
{
    
    public partial class UpdateCreditos : Migration
    {
      
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Rechazado",
                table: "Creditos",
                newName: "TieneMora");

            migrationBuilder.RenameColumn(
                name: "MontoAprobado",
                table: "Creditos",
                newName: "TotalPagar");

            migrationBuilder.RenameColumn(
                name: "FechaCreacion",
                table: "Creditos",
                newName: "FechaInicio");

            migrationBuilder.RenameColumn(
                name: "Aprobado",
                table: "Creditos",
                newName: "Renovable");

            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "Creditos",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "PagoSemanal",
                table: "Creditos",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SaldoPendiente",
                table: "Creditos",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);
        }

       
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Estado",
                table: "Creditos");

            migrationBuilder.DropColumn(
                name: "PagoSemanal",
                table: "Creditos");

            migrationBuilder.DropColumn(
                name: "SaldoPendiente",
                table: "Creditos");

            migrationBuilder.RenameColumn(
                name: "TotalPagar",
                table: "Creditos",
                newName: "MontoAprobado");

            migrationBuilder.RenameColumn(
                name: "TieneMora",
                table: "Creditos",
                newName: "Rechazado");

            migrationBuilder.RenameColumn(
                name: "Renovable",
                table: "Creditos",
                newName: "Aprobado");

            migrationBuilder.RenameColumn(
                name: "FechaInicio",
                table: "Creditos",
                newName: "FechaCreacion");
        }
    }
}
