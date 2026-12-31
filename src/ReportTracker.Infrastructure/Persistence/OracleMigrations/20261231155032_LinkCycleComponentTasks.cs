using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReportTracker.Infrastructure.Persistence.OracleMigrations
{
    /// <inheritdoc />
    public partial class LinkCycleComponentTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "component_definition_id",
                table: "rt_tracking_obligations",
                type: "RAW(16)",
                nullable: true);

            // Link historical tasks only where the report version, component name, and preparing division identify one component.
            migrationBuilder.Sql("""
                MERGE INTO "rt_tracking_obligations" task
                USING (
                    SELECT o."id" AS task_id, HEXTORAW(MIN(RAWTOHEX(c."id"))) AS component_id
                    FROM "rt_tracking_obligations" o
                    JOIN "rt_report_cycles" r ON r."id" = o."report_cycle_id"
                    JOIN "rt_component_definitions" c ON c."definition_version_id" = r."definition_version_id"
                        AND c."provider_division_id" = o."accountable_division_id"
                        AND UPPER(TRIM(c."name")) = UPPER(TRIM(o."name"))
                    WHERE o."type" = 1 AND o."component_definition_id" IS NULL
                    GROUP BY o."id"
                    HAVING COUNT(*) = 1
                ) source ON (task."id" = source.task_id)
                WHEN MATCHED THEN UPDATE SET task."component_definition_id" = source.component_id
                """);

            migrationBuilder.CreateIndex(
                name: "ix_rt_tracking_obligations_component_definition_id",
                table: "rt_tracking_obligations",
                column: "component_definition_id");

            migrationBuilder.AddForeignKey(
                name: "fk_rt_tracking_obligations_rt_component_definitions_component_definition_id",
                table: "rt_tracking_obligations",
                column: "component_definition_id",
                principalTable: "rt_component_definitions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_rt_tracking_obligations_rt_component_definitions_component_definition_id",
                table: "rt_tracking_obligations");

            migrationBuilder.DropIndex(
                name: "ix_rt_tracking_obligations_component_definition_id",
                table: "rt_tracking_obligations");

            migrationBuilder.DropColumn(
                name: "component_definition_id",
                table: "rt_tracking_obligations");
        }
    }
}
