using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IskoLink.Migrations;

public partial class ScholarshipListingDeletion : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "IsDeleted", table: "Scholarships", type: "bit",
            nullable: false, defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "IsDeleted", table: "Scholarships");
    }
}
