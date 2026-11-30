using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CargoFlow.Migrations
{
    /// <inheritdoc />
    public partial class AddedShipmentCompanyRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssignedCompanyId",
                table: "Shipments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Shipments_AssignedCompanyId",
                table: "Shipments",
                column: "AssignedCompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Shipments_UserProfile_AssignedCompanyId",
                table: "Shipments",
                column: "AssignedCompanyId",
                principalTable: "UserProfile",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Shipments_UserProfile_AssignedCompanyId",
                table: "Shipments");

            migrationBuilder.DropIndex(
                name: "IX_Shipments_AssignedCompanyId",
                table: "Shipments");

            migrationBuilder.DropColumn(
                name: "AssignedCompanyId",
                table: "Shipments");
        }
    }
}
