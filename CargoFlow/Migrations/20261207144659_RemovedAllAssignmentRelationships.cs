using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CargoFlow.Migrations
{
    /// <inheritdoc />
    public partial class RemovedAllAssignmentRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

            migrationBuilder.AddColumn<int>(
                name: "CompanyId",
                table: "ShipmentAssignments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "SubmittedDate",
                table: "Offers",
                type: "datetimeoffset",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "ExpirationDate",
                table: "Offers",
                type: "datetimeoffset",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentAssignments_CompanyId",
                table: "ShipmentAssignments",
                column: "CompanyId");

            migrationBuilder.AddForeignKey(
                name: "FK_ShipmentAssignments_UserProfile_CompanyId",
                table: "ShipmentAssignments",
                column: "CompanyId",
                principalTable: "UserProfile",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShipmentAssignments_UserProfile_CompanyId",
                table: "ShipmentAssignments");

            migrationBuilder.DropIndex(
                name: "IX_ShipmentAssignments_CompanyId",
                table: "ShipmentAssignments");

            migrationBuilder.DropColumn(
                name: "CompanyId",
                table: "ShipmentAssignments");

            migrationBuilder.AddColumn<int>(
                name: "AssignedCompanyId",
                table: "Shipments",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "SubmittedDate",
                table: "Offers",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ExpirationDate",
                table: "Offers",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset");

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
    }
}
