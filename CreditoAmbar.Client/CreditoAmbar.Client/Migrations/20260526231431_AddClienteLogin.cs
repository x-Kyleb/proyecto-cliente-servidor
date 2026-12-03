using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditoAmbar.Client.Migrations
{
    
    public partial class AddClienteLogin : Migration
    {
       
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Password",
                table: "Clientes",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Username",
                table: "Clientes",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

       
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Password",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "Username",
                table: "Clientes");
        }
    }
}
