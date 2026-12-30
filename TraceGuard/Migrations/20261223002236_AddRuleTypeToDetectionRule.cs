using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TraceGuard.Migrations;

/// <inheritdoc />
public partial class _20261223002236_AddRuleTypeToDetectionRule : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "RuleType",
            table: "DetectionRules",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "RuleType",
            table: "DetectionRules");
    }
}
