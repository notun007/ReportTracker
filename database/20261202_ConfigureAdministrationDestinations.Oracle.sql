WHENEVER SQLERROR EXIT SQL.SQLCODE ROLLBACK

ALTER TABLE "rt_access_ui_rules" ADD "administration_screen" NVARCHAR2(30)
/

UPDATE "rt_access_ui_rules" SET "administration_screen" = N'divisions'
WHERE "key" = N'Divisions'
/

UPDATE "rt_access_ui_rules" SET "administration_screen" = N'departments'
WHERE "key" = N'Recipient Departments'
/

UPDATE "rt_access_ui_rules" SET "administration_screen" = N'schedules'
WHERE "key" = N'Reporting Cycle Rules'
/

UPDATE "rt_access_ui_rules" SET "administration_screen" = N'frequencies'
WHERE "key" = N'Reporting Frequencies'
/

UPDATE "rt_access_ui_rules" SET "administration_screen" = N'access'
WHERE "key" = N'Role Assignments'
/

UPDATE "rt_access_ui_rules" SET "administration_screen" = N'roles'
WHERE "key" = N'Roles'
/

UPDATE "rt_access_ui_rules" SET "administration_screen" = N'recipients'
WHERE "key" = N'Submission Recipients'
/

UPDATE "rt_access_ui_rules" SET "administration_screen" = N'users'
WHERE "key" = N'Users'
/

ALTER TABLE "rt_access_ui_rules" ADD CONSTRAINT "ck_rt_access_ui_rules_admin_screen" CHECK ("administration_screen" IN ('users', 'access', 'roles', 'divisions', 'recipients', 'departments', 'frequencies', 'schedules'))
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261202162312_ConfigureAdministrationDestinations', N'10.0.10')
/

COMMIT
/
