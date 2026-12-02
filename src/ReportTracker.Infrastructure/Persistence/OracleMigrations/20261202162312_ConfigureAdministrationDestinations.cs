using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReportTracker.Infrastructure.Persistence.OracleMigrations
{
    /// <inheritdoc />
    public partial class ConfigureAdministrationDestinations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "administration_screen",
                table: "rt_access_ui_rules",
                type: "NVARCHAR2(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "rt_access_ui_rules",
                keyColumn: "key",
                keyValue: "Divisions",
                column: "administration_screen",
                value: "divisions");

            migrationBuilder.UpdateData(
                table: "rt_access_ui_rules",
                keyColumn: "key",
                keyValue: "Recipient Departments",
                column: "administration_screen",
                value: "departments");

            migrationBuilder.UpdateData(
                table: "rt_access_ui_rules",
                keyColumn: "key",
                keyValue: "Reporting Cycle Rules",
                column: "administration_screen",
                value: "schedules");

            migrationBuilder.UpdateData(
                table: "rt_access_ui_rules",
                keyColumn: "key",
                keyValue: "Reporting Frequencies",
                column: "administration_screen",
                value: "frequencies");

            migrationBuilder.UpdateData(
                table: "rt_access_ui_rules",
                keyColumn: "key",
                keyValue: "Role Assignments",
                column: "administration_screen",
                value: "access");

            migrationBuilder.UpdateData(
                table: "rt_access_ui_rules",
                keyColumn: "key",
                keyValue: "Roles",
                column: "administration_screen",
                value: "roles");

            migrationBuilder.UpdateData(
                table: "rt_access_ui_rules",
                keyColumn: "key",
                keyValue: "Submission Recipients",
                column: "administration_screen",
                value: "recipients");

            migrationBuilder.UpdateData(
                table: "rt_access_ui_rules",
                keyColumn: "key",
                keyValue: "Users",
                column: "administration_screen",
                value: "users");

            migrationBuilder.AddCheckConstraint(
                name: "ck_rt_access_ui_rules_admin_screen",
                table: "rt_access_ui_rules",
                sql: "\"administration_screen\" IN ('users', 'access', 'roles', 'divisions', 'recipients', 'departments', 'frequencies', 'schedules')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_rt_access_ui_rules_admin_screen",
                table: "rt_access_ui_rules");

            migrationBuilder.DropColumn(
                name: "administration_screen",
                table: "rt_access_ui_rules");
        }
    }
}
