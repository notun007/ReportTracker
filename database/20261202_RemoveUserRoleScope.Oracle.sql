WHENEVER SQLERROR EXIT SQL.SQLCODE ROLLBACK

DECLARE
    workspace_users NUMBER;
    surviving_admins NUMBER;
BEGIN
    SELECT COUNT(*) INTO workspace_users FROM "rt_app_users";
    SELECT COUNT(*) INTO surviving_admins
    FROM "rt_user_roles" a
    JOIN "rt_app_users" u ON u."id" = a."user_id"
    JOIN "rt_app_roles" r ON r."id" = a."role_id"
    JOIN "rt_role_permissions" rp ON rp."role_id" = r."id"
    JOIN "rt_permissions" p ON p."id" = rp."permission_id"
    WHERE a."is_active" = 1 AND u."is_active" = 1 AND r."is_active" = 1
        AND r."is_report_scoped" = 0 AND p."code" = N'roles.manage'
        AND a."division_id" IS NULL AND a."report_definition_id" IS NULL;
    IF workspace_users > 0 AND surviving_admins = 0 THEN
        RAISE_APPLICATION_ERROR(-20002, 'Assign roles.manage to an active global administrator before removing role scopes.');
    END IF;
END;
/

INSERT INTO "rt_audit_events" ("id", "entity_type", "entity_id", "action", "data_json", "created_at_utc", "row_version")
SELECT SYS_GUID(), N'UserRole', a."id", N'UserRoleScopeRemoved',
    JSON_OBJECT(
        KEY 'userId' VALUE RAWTOHEX(a."user_id"),
        KEY 'roleId' VALUE RAWTOHEX(a."role_id"),
        KEY 'divisionId' VALUE RAWTOHEX(a."division_id"),
        KEY 'reportDefinitionId' VALUE RAWTOHEX(a."report_definition_id"),
        KEY 'wasActive' VALUE a."is_active",
        KEY 'wasReportScopedRole' VALUE r."is_report_scoped"
    ),
    SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000')
FROM "rt_user_roles" a JOIN "rt_app_roles" r ON r."id" = a."role_id"
WHERE (a."division_id" IS NOT NULL OR a."report_definition_id" IS NOT NULL OR r."is_report_scoped" = 1)
AND NOT EXISTS (SELECT 1 FROM "rt_audit_events" e
    WHERE e."entity_id" = a."id" AND e."action" = N'UserRoleScopeRemoved')
/

UPDATE "rt_user_roles" a SET "is_active" = 0, "updated_at_utc" = SYS_EXTRACT_UTC(SYSTIMESTAMP)
WHERE a."is_active" = 1 AND (a."division_id" IS NOT NULL OR a."report_definition_id" IS NOT NULL OR
    EXISTS (SELECT 1 FROM "rt_app_roles" r WHERE r."id" = a."role_id" AND r."is_report_scoped" = 1))
/

DELETE FROM "rt_user_roles" WHERE "id" IN (
    SELECT "id" FROM (
        SELECT "id", ROW_NUMBER() OVER (PARTITION BY "user_id", "role_id"
            ORDER BY "is_active" DESC,
                CASE WHEN "division_id" IS NULL AND "report_definition_id" IS NULL THEN 0 ELSE 1 END,
                "created_at_utc", "id") AS duplicate_order
        FROM "rt_user_roles"
    ) WHERE duplicate_order > 1
)
/

UPDATE "rt_permissions" SET "description" = N'Maintain roles and assign permissions to users.' WHERE "code" = N'roles.manage' AND "description" = N'Maintain roles and assign scoped permissions to users.'
/

UPDATE "rt_permissions" SET "description" = N'Create and maintain report definitions.' WHERE "code" = N'reports.manage' AND "description" = N'Create and maintain reports in scope.'
/

UPDATE "rt_permissions" SET "description" = N'Create and generate reporting cycles.' WHERE "code" = N'cycles.manage' AND "description" = N'Create and generate reporting cycles in scope.'
/

UPDATE "rt_permissions" SET "description" = N'Manage teams across preparing divisions. Team members must belong to the component''s preparing division.' WHERE "code" = N'component.teams.manage' AND "description" = N'Manage teams in the user''s preparing division; explicit global grants cover all divisions.'
/

UPDATE "rt_permissions" SET "description" = N'View reporting tasks and status.' WHERE "code" = N'reports.monitor' AND "description" = N'View all period tasks for reports coordinated within scope.'
/

UPDATE "rt_permissions" SET "name" = N'View reporting activity' WHERE "code" = N'reports.coordinate' AND "name" = N'View coordinated reports'
/

UPDATE "rt_permissions" SET "description" = N'View report profiles, recipients, cycles, handovers, submissions and extensions.' WHERE "code" = N'reports.coordinate' AND "description" = N'View profile, recipients, cycles, handovers, submissions and extensions for explicitly scoped reports.'
/

UPDATE "rt_permissions" SET "description" = N'Approve or reject extension requests.' WHERE "code" = N'extensions.review' AND "description" = N'Approve or reject extension requests within scope.'
/

UPDATE "rt_permissions" SET "description" = N'Configure report reminder policies.' WHERE "code" = N'reminders.manage' AND "description" = N'Configure report reminder policies within scope.'
/

UPDATE "rt_permissions" SET "name" = N'Read tracking records' WHERE "code" = N'tracking.read' AND "name" = N'Read tracking records within scope'
/

UPDATE "rt_permissions" SET "description" = N'View tracking records, including work assigned to other users.' WHERE "code" = N'tracking.read' AND "description" = N'Explicit scoped monitoring access, including records not personally assigned.'
/

UPDATE "rt_permissions" SET "name" = N'Record tracking submissions' WHERE "code" = N'tracking.record' AND "name" = N'Record tracking within scope'
/

UPDATE "rt_permissions" SET "description" = N'Record tracking submissions under the explicit override permission.' WHERE "code" = N'tracking.record' AND "description" = N'Explicit scoped recording access retained for existing authorized overrides.'
/

UPDATE "rt_app_roles" SET "description" = N'Manage component teams and view reporting activity.'
WHERE "code" = N'REPORT_COORDINATOR' AND "description" = N'Manage component teams and view explicitly assigned reports.'
/

DROP INDEX "uq_rt_user_roles_user_id_role_id_division_id_report_definition_id"
/

ALTER TABLE "rt_user_roles" DROP COLUMN "division_id"
/

ALTER TABLE "rt_user_roles" DROP COLUMN "report_definition_id"
/

ALTER TABLE "rt_app_roles" DROP COLUMN "is_report_scoped"
/

CREATE UNIQUE INDEX "uq_rt_user_roles_user_id_role_id" ON "rt_user_roles" ("user_id", "role_id")
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261202133739_RemoveUserRoleScope', N'10.0.10')
/

COMMIT
/
