using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReportTracker.Infrastructure.Persistence.OracleMigrations
{
    /// <inheritdoc />
    public partial class NamedCycleRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "cycle_rule_name_id",
                table: "rt_definition_versions",
                type: "RAW(16)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "rt_cycle_rule_names",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    frequency = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    normalized_name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    calculation = table.Column<int>(type: "NUMBER(10)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rt_cycle_rule_names_id", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "rt_cycle_rule_names",
                columns: new[] { "id", "calculation", "frequency", "name", "normalized_name" },
                values: new object[] { new Guid("fa04e757-e31b-4673-8cdf-2dfa379045d6"), 2, 2, "Sunday Rule", "SUNDAY RULE" });

            migrationBuilder.CreateIndex(
                name: "ix_rt_definition_versions_cycle_rule_name_id",
                table: "rt_definition_versions",
                column: "cycle_rule_name_id");

            migrationBuilder.CreateIndex(
                name: "uq_rt_cycle_rule_names_frequency_normalized_name",
                table: "rt_cycle_rule_names",
                columns: new[] { "frequency", "normalized_name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_rt_definition_versions_rt_cycle_rule_names_cycle_rule_name_id",
                table: "rt_definition_versions",
                column: "cycle_rule_name_id",
                principalTable: "rt_cycle_rule_names",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_rt_definition_versions_rt_cycle_rule_names_cycle_rule_name_id",
                table: "rt_definition_versions");

            migrationBuilder.DropTable(
                name: "rt_cycle_rule_names");

            migrationBuilder.DropIndex(
                name: "ix_rt_definition_versions_cycle_rule_name_id",
                table: "rt_definition_versions");

            migrationBuilder.DropColumn(
                name: "cycle_rule_name_id",
                table: "rt_definition_versions");
        }
    }
}
