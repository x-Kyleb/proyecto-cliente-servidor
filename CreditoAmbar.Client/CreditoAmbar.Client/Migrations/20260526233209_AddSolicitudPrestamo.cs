using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditoAmbar.Client.Migrations
{
    
    public partial class AddSolicitudPrestamo : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Motivo",
                table: "Creditos",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

       
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Motivo",
                table: "Creditos");
        }
    }
}
