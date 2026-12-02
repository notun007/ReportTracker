using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ReportTracker.Infrastructure.Persistence.OracleMigrations
{
    /// <inheritdoc />
    public partial class DatabaseAccessConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AddColumnIfMissing(migrationBuilder, "rt_permissions", "description", "NVARCHAR2(2000)");
            AddColumnIfMissing(migrationBuilder, "rt_permissions", "global_only", "NUMBER(1) DEFAULT 0 NOT NULL");
            AddColumnIfMissing(migrationBuilder, "rt_permissions", "group_name", "NVARCHAR2(2000)");
            AddColumnIfMissing(migrationBuilder, "rt_app_roles", "is_report_scoped", "NUMBER(1) DEFAULT 0 NOT NULL");

            migrationBuilder.Sql("""
                DECLARE
                    table_exists NUMBER;
                BEGIN
                    SELECT COUNT(*) INTO table_exists FROM user_tables WHERE table_name = 'rt_access_ui_rules';
                    IF table_exists = 0 THEN
                        EXECUTE IMMEDIATE 'CREATE TABLE "rt_access_ui_rules" (
                            "key" NVARCHAR2(100) NOT NULL,
                            "group_id" NVARCHAR2(2000),
                            "group_title" NVARCHAR2(2000),
                            "group_icon" NVARCHAR2(2000),
                            "group_tone" NVARCHAR2(2000),
                            "label" NVARCHAR2(2000),
                            "icon" NVARCHAR2(2000),
                            "display_order" NUMBER(10) NOT NULL,
                            "permission_codes" NVARCHAR2(2000),
                            "allow_all" NUMBER(1) NOT NULL,
                            "is_enabled" NUMBER(1) NOT NULL,
                            CONSTRAINT "pk_rt_access_ui_rules_key" PRIMARY KEY ("key")
                        )';
                    END IF;
                END;
                """);
            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'users.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Administration', p."description" = 'Create, update, activate and deactivate accounts; reset passwords.', p."global_only" = 1
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Manage users', 'Administration', 'Create, update, activate and deactivate accounts; reset passwords.', 1, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'divisions.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Administration', p."description" = 'Maintain organizational divisions.', p."global_only" = 1
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Manage divisions', 'Administration', 'Maintain organizational divisions.', 1, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'roles.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Administration', p."description" = 'Maintain roles and assign scoped permissions to users.', p."global_only" = 1
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Manage roles and access', 'Administration', 'Maintain roles and assign scoped permissions to users.', 1, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'administration.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Administration', p."description" = 'Manage recipients, frequencies, cycle presets and global automation.', p."global_only" = 1
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Manage reference data and automation', 'Administration', 'Manage recipients, frequencies, cycle presets and global automation.', 1, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'reports.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Create and maintain reports in scope.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Manage report definitions', 'Report configuration', 'Create and maintain reports in scope.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'cycles.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Create and generate reporting cycles in scope.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Manage reporting cycles', 'Report configuration', 'Create and generate reporting cycles in scope.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'components.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Define components and preparing divisions.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Define components', 'Report configuration', 'Define components and preparing divisions.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'component.teams.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Manage teams in the user''s preparing division; explicit global grants cover all divisions.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Manage component teams', 'Report configuration', 'Manage teams in the user''s preparing division; explicit global grants cover all divisions.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'responsibilities.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Manage coordinating, receiving and final submitting assignments.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Assign report responsibilities', 'Report configuration', 'Manage coordinating, receiving and final submitting assignments.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'reports.monitor' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'View all period tasks for reports coordinated within scope.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Monitor reports', 'Monitoring and review', 'View all period tasks for reports coordinated within scope.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'reports.coordinate' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'View profile, recipients, cycles, handovers, submissions and extensions for explicitly scoped reports.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'View coordinated reports', 'Monitoring and review', 'View profile, recipients, cycles, handovers, submissions and extensions for explicitly scoped reports.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'evidence.review' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'Review evidence while retaining the existing self-review restrictions.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Review evidence', 'Monitoring and review', 'Review evidence while retaining the existing self-review restrictions.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'extensions.review' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'Approve or reject extension requests within scope.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Review deadline extensions', 'Monitoring and review', 'Approve or reject extension requests within scope.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'reminders.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'Configure report reminder policies within scope.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Manage report reminders', 'Monitoring and review', 'Configure report reminder policies within scope.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'components.read' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'View components explicitly assigned to the user.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'View assigned components', 'Operational assignments', 'View components explicitly assigned to the user.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'components.submit' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'Record sending only where existing preparer assignment rules permit it.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Record component submission', 'Operational assignments', 'Record sending only where existing preparer assignment rules permit it.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'component.receive' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'View incoming work and confirm receipt only with an active receiving assignment.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Receive assigned components', 'Operational assignments', 'View incoming work and confirm receipt only with an active receiving assignment.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'reports.read' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'View explicitly assigned final-submission tasks.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'View assigned final submissions', 'Operational assignments', 'View explicitly assigned final-submission tasks.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'report.submit' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'Record final submission for assigned reports after readiness checks pass.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Record final submission', 'Operational assignments', 'Record final submission for assigned reports after readiness checks pass.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'evidence.upload' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'Upload evidence for work the user is authorized to record.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Upload evidence for assigned work', 'Operational assignments', 'Upload evidence for work the user is authorized to record.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'tracking.read' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Additional access', p."description" = 'Explicit scoped monitoring access, including records not personally assigned.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Read tracking records within scope', 'Additional access', 'Explicit scoped monitoring access, including records not personally assigned.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                MERGE INTO "rt_permissions" p
                USING (SELECT 'tracking.record' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
                WHEN MATCHED THEN UPDATE SET p."group_name" = 'Additional access', p."description" = 'Explicit scoped recording access retained for existing authorized overrides.', p."global_only" = 0
                WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
                VALUES (SYS_GUID(), seed.permission_code, 'Record tracking within scope', 'Additional access', 'Explicit scoped recording access retained for existing authorized overrides.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
                """);

            migrationBuilder.Sql("""
                UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Maintain users, roles and system settings.')
                WHERE "code" = 'SYS_ADMIN'
                """);
            migrationBuilder.Sql("""
                UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Configure reports and coordinate reporting activities.')
                WHERE "code" = 'REPORT_ADMIN'
                """);
            migrationBuilder.Sql("""
                UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Prepare components assigned to you.')
                WHERE "code" = 'REPORT_PREPARER'
                """);
            migrationBuilder.Sql("""
                UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Receive components assigned to you.')
                WHERE "code" = 'COMPONENT_RECEIVER'
                """);
            migrationBuilder.Sql("""
                UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Submit reports assigned to you.')
                WHERE "code" = 'FINAL_SUBMITTER'
                """);
            migrationBuilder.Sql("""
                UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Manage component teams and view explicitly assigned reports.'), "is_report_scoped" = 1
                WHERE "code" = 'REPORT_COORDINATOR'
                """);

            migrationBuilder.InsertData(
                table: "rt_access_ui_rules",
                columns: new[] { "key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes" },
                values: new object[,]
                {
                    { "Component Submission", false, 9, "submission-group", "submissions", "Submissions", "emerald", "send", true, "Component Submission", "components.read,components.submit,tracking.read,tracking.record,reports.monitor,reports.coordinate" },
                    { "Component Teams", false, 5, "report-admin", "report-administration", "Report Administration", "cyan", "team", true, "Component Teams", "component.teams.manage" },
                    { "coordinateReports", false, 0, null, null, null, null, null, true, null, "reports.coordinate" },
                    { "Deadline Extensions", false, 14, "monitor", "monitoring", "Monitoring", "amber", "clock", true, "Deadline Extensions", "components.read,components.submit,reports.read,report.submit,component.receive,tracking.read,tracking.record,reports.monitor,reports.coordinate,extensions.review" },
                    { "Divisions", false, 19, "settings", "system-configuration", "System Configuration", "slate", "building", true, "Divisions", "divisions.manage" },
                    { "Incoming Components", false, 10, "submission-group", "submissions", "Submissions", "emerald", "inbox", true, "Incoming Components", "component.receive" },
                    { "Incoming Readiness", false, 11, "submission-group", "submissions", "Submissions", "emerald", "inbox", true, "Incoming Readiness", "reports.coordinate" },
                    { "Main Report Submission", false, 13, "submission-group", "submissions", "Submissions", "emerald", "upload", true, "Main Report Submission", "reports.read,report.submit,tracking.read,tracking.record,reports.monitor,reports.coordinate" },
                    { "manageComponents", false, 0, null, null, null, null, null, true, null, "components.manage" },
                    { "manageCycles", false, 0, null, null, null, null, null, true, null, "cycles.manage" },
                    { "manageDivisions", false, 0, null, null, null, null, null, true, null, "divisions.manage" },
                    { "manageReference", false, 0, null, null, null, null, null, true, null, "administration.manage" },
                    { "manageReports", false, 0, null, null, null, null, null, true, null, "reports.manage" },
                    { "manageResponsibilities", false, 0, null, null, null, null, null, true, null, "responsibilities.manage" },
                    { "manageRoles", false, 0, null, null, null, null, null, true, null, "roles.manage" },
                    { "manageUsers", false, 0, null, null, null, null, null, true, null, "users.manage" },
                    { "operateSubmissions", false, 0, null, null, null, null, null, true, null, "components.submit,report.submit,tracking.record,responsibilities.manage,evidence.review" },
                    { "readDivisions", false, 0, null, null, null, null, null, true, null, "divisions.manage,users.manage,roles.manage" },
                    { "readRoles", false, 0, null, null, null, null, null, true, null, "roles.manage,users.manage" },
                    { "readUsers", false, 0, null, null, null, null, null, true, null, "users.manage,roles.manage" },
                    { "Recipient Departments", false, 21, "settings", "system-configuration", "System Configuration", "slate", "department", true, "Recipient Departments", "administration.manage" },
                    { "Reminder Settings", false, 15, "monitor", "monitoring", "Monitoring", "amber", "bell", true, "Reminder Settings", "reminders.manage,reports.monitor,administration.manage" },
                    { "Report Configuration", false, 4, "report-admin", "report-administration", "Report Administration", "cyan", "report-settings", true, "Report Configuration", "reports.manage,cycles.manage,components.manage,responsibilities.manage,reports.monitor" },
                    { "Report Profile", false, 6, "report-admin", "report-administration", "Report Administration", "cyan", "register", true, "Report Profile", "reports.coordinate" },
                    { "Report Register", true, 2, "overview", "overview", "Overview", "blue", "register", true, "Report Register", "" },
                    { "Reporting Calendar", true, 3, "overview", "overview", "Overview", "blue", "calendar", true, "Reporting Calendar", "" },
                    { "Reporting Cycle Rules", false, 23, "settings", "system-configuration", "System Configuration", "slate", "cycle", true, "Reporting Cycle Rules", "administration.manage" },
                    { "Reporting Cycles", false, 7, "report-admin", "report-administration", "Report Administration", "cyan", "cycle", true, "Reporting Cycles", "reports.coordinate" },
                    { "Reporting Frequencies", false, 22, "settings", "system-configuration", "System Configuration", "slate", "repeat", true, "Reporting Frequencies", "administration.manage" },
                    { "Reporting Overview", true, 1, "overview", "overview", "Overview", "blue", "dashboard", true, "Reporting Overview", "" },
                    { "reviewExtensions", false, 0, null, null, null, null, null, true, null, "extensions.review" },
                    { "Role Assignments", false, 17, "access", "access-management", "Access Management", "violet", "key", true, "Role Assignments", "roles.manage" },
                    { "Roles", false, 18, "access", "access-management", "Access Management", "violet", "shield", true, "Roles", "roles.manage,users.manage" },
                    { "Submission Readiness", false, 12, "submission-group", "submissions", "Submissions", "emerald", "checklist", true, "Submission Readiness", "reports.read,report.submit,tracking.read,tracking.record,reports.monitor,reports.coordinate" },
                    { "Submission Recipient", false, 8, "report-admin", "report-administration", "Report Administration", "cyan", "recipient", true, "Submission Recipient", "reports.coordinate" },
                    { "Submission Recipients", false, 20, "settings", "system-configuration", "System Configuration", "slate", "recipient", true, "Submission Recipients", "administration.manage" },
                    { "Users", false, 16, "access", "access-management", "Access Management", "violet", "users", true, "Users", "users.manage" }
                });
        }

        // Oracle commits DDL immediately. A retry after a failed data step can reuse these columns.
        private static void AddColumnIfMissing(MigrationBuilder migrationBuilder, string table, string column, string definition)
        {
            migrationBuilder.Sql($$"""
                DECLARE
                    column_exists NUMBER;
                BEGIN
                    SELECT COUNT(*) INTO column_exists FROM user_tab_columns
                    WHERE table_name = '{{table}}' AND column_name = '{{column}}';
                    IF column_exists = 0 THEN
                        EXECUTE IMMEDIATE 'ALTER TABLE "{{table}}" ADD "{{column}}" {{definition}}';
                    END IF;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DECLARE
                    scoped_assignments NUMBER;
                BEGIN
                    SELECT COUNT(*) INTO scoped_assignments
                    FROM "rt_app_roles" r JOIN "rt_user_roles" u ON r."id" = u."role_id"
                    WHERE r."is_report_scoped" = 1 AND r."code" <> 'REPORT_COORDINATOR' AND u."is_active" = 1;
                    IF scoped_assignments > 0 THEN
                        RAISE_APPLICATION_ERROR(-20001, 'Remove active assignments to custom report-scoped roles before reverting access configuration.');
                    END IF;
                END;
                """);

            migrationBuilder.DropTable(
                name: "rt_access_ui_rules");

            migrationBuilder.DropColumn(
                name: "description",
                table: "rt_permissions");

            migrationBuilder.DropColumn(
                name: "global_only",
                table: "rt_permissions");

            migrationBuilder.DropColumn(
                name: "group_name",
                table: "rt_permissions");

            migrationBuilder.DropColumn(
                name: "is_report_scoped",
                table: "rt_app_roles");
        }
    }
}
