WHENEVER SQLERROR EXIT SQL.SQLCODE ROLLBACK

DECLARE
    column_exists NUMBER;
BEGIN
    SELECT COUNT(*) INTO column_exists FROM user_tab_columns
    WHERE table_name = 'rt_permissions' AND column_name = 'description';
    IF column_exists = 0 THEN
        EXECUTE IMMEDIATE 'ALTER TABLE "rt_permissions" ADD "description" NVARCHAR2(2000)';
    END IF;
END;
/

DECLARE
    column_exists NUMBER;
BEGIN
    SELECT COUNT(*) INTO column_exists FROM user_tab_columns
    WHERE table_name = 'rt_permissions' AND column_name = 'global_only';
    IF column_exists = 0 THEN
        EXECUTE IMMEDIATE 'ALTER TABLE "rt_permissions" ADD "global_only" NUMBER(1) DEFAULT 0 NOT NULL';
    END IF;
END;
/

DECLARE
    column_exists NUMBER;
BEGIN
    SELECT COUNT(*) INTO column_exists FROM user_tab_columns
    WHERE table_name = 'rt_permissions' AND column_name = 'group_name';
    IF column_exists = 0 THEN
        EXECUTE IMMEDIATE 'ALTER TABLE "rt_permissions" ADD "group_name" NVARCHAR2(2000)';
    END IF;
END;
/

DECLARE
    column_exists NUMBER;
BEGIN
    SELECT COUNT(*) INTO column_exists FROM user_tab_columns
    WHERE table_name = 'rt_app_roles' AND column_name = 'is_report_scoped';
    IF column_exists = 0 THEN
        EXECUTE IMMEDIATE 'ALTER TABLE "rt_app_roles" ADD "is_report_scoped" NUMBER(1) DEFAULT 0 NOT NULL';
    END IF;
END;
/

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
/

MERGE INTO "rt_permissions" p
USING (SELECT 'users.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Administration', p."description" = 'Create, update, activate and deactivate accounts; reset passwords.', p."global_only" = 1
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage users', 'Administration', 'Create, update, activate and deactivate accounts; reset passwords.', 1, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'divisions.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Administration', p."description" = 'Maintain organizational divisions.', p."global_only" = 1
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage divisions', 'Administration', 'Maintain organizational divisions.', 1, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'roles.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Administration', p."description" = 'Maintain roles and assign scoped permissions to users.', p."global_only" = 1
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage roles and access', 'Administration', 'Maintain roles and assign scoped permissions to users.', 1, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'administration.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Administration', p."description" = 'Manage recipients, frequencies, cycle presets and global automation.', p."global_only" = 1
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage reference data and automation', 'Administration', 'Manage recipients, frequencies, cycle presets and global automation.', 1, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'reports.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Create and maintain reports in scope.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage report definitions', 'Report configuration', 'Create and maintain reports in scope.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'cycles.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Create and generate reporting cycles in scope.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage reporting cycles', 'Report configuration', 'Create and generate reporting cycles in scope.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'components.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Define components and preparing divisions.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Define components', 'Report configuration', 'Define components and preparing divisions.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'component.teams.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Manage teams in the user''s preparing division; explicit global grants cover all divisions.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage component teams', 'Report configuration', 'Manage teams in the user''s preparing division; explicit global grants cover all divisions.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'responsibilities.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Manage coordinating, receiving and final submitting assignments.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Assign report responsibilities', 'Report configuration', 'Manage coordinating, receiving and final submitting assignments.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'reports.monitor' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'View all period tasks for reports coordinated within scope.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Monitor reports', 'Monitoring and review', 'View all period tasks for reports coordinated within scope.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'reports.coordinate' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'View profile, recipients, cycles, handovers, submissions and extensions for explicitly scoped reports.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'View coordinated reports', 'Monitoring and review', 'View profile, recipients, cycles, handovers, submissions and extensions for explicitly scoped reports.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'evidence.review' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'Review evidence while retaining the existing self-review restrictions.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Review evidence', 'Monitoring and review', 'Review evidence while retaining the existing self-review restrictions.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'extensions.review' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'Approve or reject extension requests within scope.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Review deadline extensions', 'Monitoring and review', 'Approve or reject extension requests within scope.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'reminders.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'Configure report reminder policies within scope.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage report reminders', 'Monitoring and review', 'Configure report reminder policies within scope.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'components.read' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'View components explicitly assigned to the user.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'View assigned components', 'Operational assignments', 'View components explicitly assigned to the user.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'components.submit' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'Record sending only where existing preparer assignment rules permit it.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Record component submission', 'Operational assignments', 'Record sending only where existing preparer assignment rules permit it.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'component.receive' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'View incoming work and confirm receipt only with an active receiving assignment.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Receive assigned components', 'Operational assignments', 'View incoming work and confirm receipt only with an active receiving assignment.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'reports.read' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'View explicitly assigned final-submission tasks.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'View assigned final submissions', 'Operational assignments', 'View explicitly assigned final-submission tasks.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'report.submit' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'Record final submission for assigned reports after readiness checks pass.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Record final submission', 'Operational assignments', 'Record final submission for assigned reports after readiness checks pass.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'evidence.upload' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Operational assignments', p."description" = 'Upload evidence for work the user is authorized to record.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Upload evidence for assigned work', 'Operational assignments', 'Upload evidence for work the user is authorized to record.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'tracking.read' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Additional access', p."description" = 'Explicit scoped monitoring access, including records not personally assigned.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Read tracking records within scope', 'Additional access', 'Explicit scoped monitoring access, including records not personally assigned.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'tracking.record' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Additional access', p."description" = 'Explicit scoped recording access retained for existing authorized overrides.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Record tracking within scope', 'Additional access', 'Explicit scoped recording access retained for existing authorized overrides.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Maintain users, roles and system settings.')
WHERE "code" = 'SYS_ADMIN'
/

UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Configure reports and coordinate reporting activities.')
WHERE "code" = 'REPORT_ADMIN'
/

UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Prepare components assigned to you.')
WHERE "code" = 'REPORT_PREPARER'
/

UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Receive components assigned to you.')
WHERE "code" = 'COMPONENT_RECEIVER'
/

UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Submit reports assigned to you.')
WHERE "code" = 'FINAL_SUBMITTER'
/

UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Manage component teams and view explicitly assigned reports.'), "is_report_scoped" = 1
WHERE "code" = 'REPORT_COORDINATOR'
/

BEGIN
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Component Submission', 0, 9, N'submission-group', N'submissions', N'Submissions', N'emerald', N'send', 1, N'Component Submission', N'components.read,components.submit,tracking.read,tracking.record,reports.monitor,reports.coordinate');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Component Teams', 0, 5, N'report-admin', N'report-administration', N'Report Administration', N'cyan', N'team', 1, N'Component Teams', N'component.teams.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'coordinateReports', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'reports.coordinate');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Deadline Extensions', 0, 14, N'monitor', N'monitoring', N'Monitoring', N'amber', N'clock', 1, N'Deadline Extensions', N'components.read,components.submit,reports.read,report.submit,component.receive,tracking.read,tracking.record,reports.monitor,reports.coordinate,extensions.review');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Divisions', 0, 19, N'settings', N'system-configuration', N'System Configuration', N'slate', N'building', 1, N'Divisions', N'divisions.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Incoming Components', 0, 10, N'submission-group', N'submissions', N'Submissions', N'emerald', N'inbox', 1, N'Incoming Components', N'component.receive');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Incoming Readiness', 0, 11, N'submission-group', N'submissions', N'Submissions', N'emerald', N'inbox', 1, N'Incoming Readiness', N'reports.coordinate');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Main Report Submission', 0, 13, N'submission-group', N'submissions', N'Submissions', N'emerald', N'upload', 1, N'Main Report Submission', N'reports.read,report.submit,tracking.read,tracking.record,reports.monitor,reports.coordinate');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'manageComponents', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'components.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'manageCycles', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'cycles.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'manageDivisions', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'divisions.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'manageReference', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'administration.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'manageReports', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'reports.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'manageResponsibilities', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'responsibilities.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'manageRoles', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'roles.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'manageUsers', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'users.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'operateSubmissions', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'components.submit,report.submit,tracking.record,responsibilities.manage,evidence.review');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'readDivisions', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'divisions.manage,users.manage,roles.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'readRoles', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'roles.manage,users.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'readUsers', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'users.manage,roles.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Recipient Departments', 0, 21, N'settings', N'system-configuration', N'System Configuration', N'slate', N'department', 1, N'Recipient Departments', N'administration.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Reminder Settings', 0, 15, N'monitor', N'monitoring', N'Monitoring', N'amber', N'bell', 1, N'Reminder Settings', N'reminders.manage,reports.monitor,administration.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Report Configuration', 0, 4, N'report-admin', N'report-administration', N'Report Administration', N'cyan', N'report-settings', 1, N'Report Configuration', N'reports.manage,cycles.manage,components.manage,responsibilities.manage,reports.monitor');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Report Profile', 0, 6, N'report-admin', N'report-administration', N'Report Administration', N'cyan', N'register', 1, N'Report Profile', N'reports.coordinate');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Report Register', 1, 2, N'overview', N'overview', N'Overview', N'blue', N'register', 1, N'Report Register', NULL);
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Reporting Calendar', 1, 3, N'overview', N'overview', N'Overview', N'blue', N'calendar', 1, N'Reporting Calendar', NULL);
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Reporting Cycle Rules', 0, 23, N'settings', N'system-configuration', N'System Configuration', N'slate', N'cycle', 1, N'Reporting Cycle Rules', N'administration.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Reporting Cycles', 0, 7, N'report-admin', N'report-administration', N'Report Administration', N'cyan', N'cycle', 1, N'Reporting Cycles', N'reports.coordinate');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Reporting Frequencies', 0, 22, N'settings', N'system-configuration', N'System Configuration', N'slate', N'repeat', 1, N'Reporting Frequencies', N'administration.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Reporting Overview', 1, 1, N'overview', N'overview', N'Overview', N'blue', N'dashboard', 1, N'Reporting Overview', NULL);
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'reviewExtensions', 0, 0, NULL, NULL, NULL, NULL, NULL, 1, NULL, N'extensions.review');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Role Assignments', 0, 17, N'access', N'access-management', N'Access Management', N'violet', N'key', 1, N'Role Assignments', N'roles.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Roles', 0, 18, N'access', N'access-management', N'Access Management', N'violet', N'shield', 1, N'Roles', N'roles.manage,users.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Submission Readiness', 0, 12, N'submission-group', N'submissions', N'Submissions', N'emerald', N'checklist', 1, N'Submission Readiness', N'reports.read,report.submit,tracking.read,tracking.record,reports.monitor,reports.coordinate');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Submission Recipient', 0, 8, N'report-admin', N'report-administration', N'Report Administration', N'cyan', N'recipient', 1, N'Submission Recipient', N'reports.coordinate');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Submission Recipients', 0, 20, N'settings', N'system-configuration', N'System Configuration', N'slate', N'recipient', 1, N'Submission Recipients', N'administration.manage');
INSERT INTO "rt_access_ui_rules" ("key", "allow_all", "display_order", "group_icon", "group_id", "group_title", "group_tone", "icon", "is_enabled", "label", "permission_codes")
VALUES (N'Users', 0, 16, N'access', N'access-management', N'Access Management', N'violet', N'users', 1, N'Users', N'users.manage');
END;
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261202111603_DatabaseAccessConfiguration', N'10.0.10')
/

COMMIT
/
