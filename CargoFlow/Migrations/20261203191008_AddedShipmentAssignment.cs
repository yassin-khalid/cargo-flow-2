using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CargoFlow.Migrations
{
    /// <inheritdoc />
    public partial class AddedShipmentAssignment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "DateTime",
                table: "ShipmentStatusHistories",
                type: "datetimeoffset",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "GetUTCDATE()");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "ReadAt",
                table: "Notifications",
                type: "datetimeoffset",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "Notifications",
                type: "datetimeoffset",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Offers_Id_ShipmentId",
                table: "Offers",
                columns: new[] { "Id", "ShipmentId" });

            migrationBuilder.CreateTable(
                name: "ShipmentAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShipmentId = table.Column<int>(type: "int", nullable: false),
                    OfferId = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AssignedByCustomerId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShipmentAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShipmentAssignments_Offers_OfferId_ShipmentId",
                        columns: x => new { x.OfferId, x.ShipmentId },
                        principalTable: "Offers",
                        principalColumns: new[] { "Id", "ShipmentId" });
                    table.ForeignKey(
                        name: "FK_ShipmentAssignments_Shipments_ShipmentId",
                        column: x => x.ShipmentId,
                        principalTable: "Shipments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ShipmentAssignments_UserProfile_AssignedByCustomerId",
                        column: x => x.AssignedByCustomerId,
                        principalTable: "UserProfile",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Offers_Id_ShipmentId",
                table: "Offers",
                columns: new[] { "Id", "ShipmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentAssignments_AssignedByCustomerId",
                table: "ShipmentAssignments",
                column: "AssignedByCustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentAssignments_OfferId_ShipmentId",
                table: "ShipmentAssignments",
                columns: new[] { "OfferId", "ShipmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_ShipmentAssignments_ShipmentId",
                table: "ShipmentAssignments",
                column: "ShipmentId",
                unique: true,
                filter: "[Status] IN (N'Accepted', N'Assigned', N'InProgress')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShipmentAssignments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Offers_Id_ShipmentId",
                table: "Offers");

            migrationBuilder.DropIndex(
                name: "IX_Offers_Id_ShipmentId",
                table: "Offers");

            migrationBuilder.AlterColumn<DateTime>(
                name: "DateTime",
                table: "ShipmentStatusHistories",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GetUTCDATE()",
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ReadAt",
                table: "Notifications",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Notifications",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset");
        }
    }
}
