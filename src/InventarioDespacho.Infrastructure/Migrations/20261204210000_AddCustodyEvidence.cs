using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace InventarioDespacho.Infrastructure.Migrations;

public partial class AddCustodyEvidence : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var name in new[] { "CustodianName", "DeliveryCondition", "ReturnCondition", "ReturnNotes" })
            migrationBuilder.AddColumn<string>(name, "AssetAssignmentLogs", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<DateTime>("RegisteredAt", "AssetUnits", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<DateTime>("RetiredAt", "AssetUnits", type: "TEXT", nullable: true);
        migrationBuilder.AddColumn<int>("AssignmentLogId", "AssetUnitPhotos", type: "INTEGER", nullable: true);
        migrationBuilder.AddColumn<bool>("IsReturnEvidence", "AssetUnitPhotos", type: "INTEGER", nullable: true);
        migrationBuilder.CreateIndex("IX_AssetUnitPhotos_AssignmentLogId", "AssetUnitPhotos", "AssignmentLogId");
        migrationBuilder.AddForeignKey("FK_AssetUnitPhotos_AssetAssignmentLogs_AssignmentLogId", "AssetUnitPhotos", "AssignmentLogId", "AssetAssignmentLogs", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.DropForeignKey("FK_AssetAssignmentLogs_AssetUnits_AssetUnitId", "AssetAssignmentLogs");
        migrationBuilder.AddForeignKey("FK_AssetAssignmentLogs_AssetUnits_AssetUnitId", "AssetAssignmentLogs", "AssetUnitId", "AssetUnits", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_AssetUnitPhotos_AssetAssignmentLogs_AssignmentLogId", "AssetUnitPhotos");
        migrationBuilder.DropForeignKey("FK_AssetAssignmentLogs_AssetUnits_AssetUnitId", "AssetAssignmentLogs");
        migrationBuilder.AddForeignKey("FK_AssetAssignmentLogs_AssetUnits_AssetUnitId", "AssetAssignmentLogs", "AssetUnitId", "AssetUnits", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
        migrationBuilder.DropIndex("IX_AssetUnitPhotos_AssignmentLogId", "AssetUnitPhotos");
        foreach (var name in new[] { "CustodianName", "DeliveryCondition", "ReturnCondition", "ReturnNotes" }) migrationBuilder.DropColumn(name, "AssetAssignmentLogs");
        migrationBuilder.DropColumn("RegisteredAt", "AssetUnits");
        migrationBuilder.DropColumn("RetiredAt", "AssetUnits");
        migrationBuilder.DropColumn("AssignmentLogId", "AssetUnitPhotos");
        migrationBuilder.DropColumn("IsReturnEvidence", "AssetUnitPhotos");
    }
}
