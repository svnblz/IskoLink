using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskoLink.Migrations;

public partial class ScholarshipDeletionHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "DeletedAtUtc", table: "Scholarships", type: "datetime2",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "DeletedAtUtc", table: "Scholarships");
    }
}
