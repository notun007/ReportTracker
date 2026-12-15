using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReportTracker.Infrastructure.Persistence.OracleMigrations
{
    /// <inheritdoc />
    public partial class ContinuousWeeklyCycles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_rt_cycle_rule_names_weekday",
                table: "rt_cycle_rule_names");

            migrationBuilder.AddColumn<int>(
                name: "days_after_start",
                table: "rt_cycle_rule_names",
                type: "NUMBER(10)",
                nullable: true);

            migrationBuilder.Sql("""UPDATE "rt_cycle_rule_names" SET "days_after_start" = 6 WHERE "calculation" = 2""");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rt_cycle_rule_names_weekday",
                table: "rt_cycle_rule_names",
                sql: "(\"calculation\" IS NOT NULL AND \"calculation\" = 2 AND \"frequency\" = 2 AND \"start_weekday\" IS NOT NULL AND \"start_weekday\" BETWEEN 0 AND 6 AND \"days_after_start\" IS NOT NULL AND \"days_after_start\" BETWEEN 0 AND 365) OR ((\"calculation\" IS NULL OR \"calculation\" <> 2) AND \"start_weekday\" IS NULL AND \"days_after_start\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_rt_cycle_rule_names_weekday",
                table: "rt_cycle_rule_names");

            migrationBuilder.DropColumn(
                name: "days_after_start",
                table: "rt_cycle_rule_names");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rt_cycle_rule_names_weekday",
                table: "rt_cycle_rule_names",
                sql: "(\"calculation\" IS NOT NULL AND \"calculation\" = 2 AND \"frequency\" = 2 AND \"start_weekday\" IS NOT NULL AND \"start_weekday\" BETWEEN 0 AND 6) OR ((\"calculation\" IS NULL OR \"calculation\" <> 2) AND \"start_weekday\" IS NULL)");
        }
    }
}
