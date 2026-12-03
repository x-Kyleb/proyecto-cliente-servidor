using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CreditoAmbar.Client.Migrations
{
    /// <inheritdoc />
    public partial class LigarGarantiasAvalesACreditos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CreditoId",
                table: "Garantias",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CreditoId",
                table: "Avales",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Garantias_CreditoId",
                table: "Garantias",
                column: "CreditoId");

            migrationBuilder.CreateIndex(
                name: "IX_Avales_CreditoId",
                table: "Avales",
                column: "CreditoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Avales_Creditos_CreditoId",
                table: "Avales",
                column: "CreditoId",
                principalTable: "Creditos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Garantias_Creditos_CreditoId",
                table: "Garantias",
                column: "CreditoId",
                principalTable: "Creditos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Avales_Creditos_CreditoId",
                table: "Avales");

            migrationBuilder.DropForeignKey(
                name: "FK_Garantias_Creditos_CreditoId",
                table: "Garantias");

            migrationBuilder.DropIndex(
                name: "IX_Garantias_CreditoId",
                table: "Garantias");

            migrationBuilder.DropIndex(
                name: "IX_Avales_CreditoId",
                table: "Avales");

            migrationBuilder.DropColumn(
                name: "CreditoId",
                table: "Garantias");

            migrationBuilder.DropColumn(
                name: "CreditoId",
                table: "Avales");
        }
    }
}
