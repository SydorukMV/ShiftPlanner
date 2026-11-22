using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814

namespace ShiftPlanner.Data.Migrations
{
    public partial class AddStaffingRequirements : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StaffingRequirements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkZoneId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    MinEmployees = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffingRequirements", x => x.Id);
                    table.CheckConstraint("CK_StaffingRequirements_MinEmployees", "[MinEmployees] BETWEEN 1 AND 20");
                    table.ForeignKey(
                        name: "FK_StaffingRequirements_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffingRequirements_WorkZones_WorkZoneId",
                        column: x => x.WorkZoneId,
                        principalTable: "WorkZones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "StaffingRequirements",
                columns: new[] { "Id", "MinEmployees", "RoleId", "WorkZoneId" },
                values: new object[,]
                {
                    { 1, 2, 1, 1 },
                    { 2, 1, 2, 2 },
                    { 3, 1, 3, 3 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_StaffingRequirements_RoleId",
                table: "StaffingRequirements",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffingRequirements_WorkZoneId_RoleId",
                table: "StaffingRequirements",
                columns: new[] { "WorkZoneId", "RoleId" },
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StaffingRequirements");
        }
    }
}
