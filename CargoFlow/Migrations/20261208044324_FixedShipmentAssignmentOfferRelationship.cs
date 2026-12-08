using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CargoFlow.Migrations
{
    /// <inheritdoc />
    public partial class FixedShipmentAssignmentOfferRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShipmentAssignments_Offers_OfferId_ShipmentId",
                table: "ShipmentAssignments");

            migrationBuilder.DropIndex(
                name: "IX_ShipmentAssignments_OfferId_ShipmentId",
                table: "ShipmentAssignments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Offers_Id_ShipmentId",
                table: "Offers");

            migrationBuilder.DropIndex(
                name: "IX_Offers_Id_ShipmentId",
                table: "Offers");

            migrationBuilder.DropIndex(
                name: "IX_Offers_ShipmentId_CompanyId",
                table: "Offers");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Offers_Id_ShipmentId_CompanyId",
                table: "Offers",
                columns: new[] { "Id", "ShipmentId", "CompanyId" });

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentAssignments_OfferId_ShipmentId_CompanyId",
                table: "ShipmentAssignments",
                columns: new[] { "OfferId", "ShipmentId", "CompanyId" });

            migrationBuilder.CreateIndex(
                name: "IX_Offers_Id_ShipmentId_CompanyId",
                table: "Offers",
                columns: new[] { "Id", "ShipmentId", "CompanyId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ShipmentAssignments_Offers_OfferId_ShipmentId_CompanyId",
                table: "ShipmentAssignments",
                columns: new[] { "OfferId", "ShipmentId", "CompanyId" },
                principalTable: "Offers",
                principalColumns: new[] { "Id", "ShipmentId", "CompanyId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShipmentAssignments_Offers_OfferId_ShipmentId_CompanyId",
                table: "ShipmentAssignments");

            migrationBuilder.DropIndex(
                name: "IX_ShipmentAssignments_OfferId_ShipmentId_CompanyId",
                table: "ShipmentAssignments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Offers_Id_ShipmentId_CompanyId",
                table: "Offers");

            migrationBuilder.DropIndex(
                name: "IX_Offers_Id_ShipmentId_CompanyId",
                table: "Offers");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Offers_Id_ShipmentId",
                table: "Offers",
                columns: new[] { "Id", "ShipmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentAssignments_OfferId_ShipmentId",
                table: "ShipmentAssignments",
                columns: new[] { "OfferId", "ShipmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Offers_Id_ShipmentId",
                table: "Offers",
                columns: new[] { "Id", "ShipmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Offers_ShipmentId_CompanyId",
                table: "Offers",
                columns: new[] { "ShipmentId", "CompanyId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ShipmentAssignments_Offers_OfferId_ShipmentId",
                table: "ShipmentAssignments",
                columns: new[] { "OfferId", "ShipmentId" },
                principalTable: "Offers",
                principalColumns: new[] { "Id", "ShipmentId" });
        }
    }
}
