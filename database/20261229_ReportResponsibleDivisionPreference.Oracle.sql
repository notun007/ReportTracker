ALTER TABLE "rt_report_definitions" ADD "use_same_responsible_division" NUMBER(1) DEFAULT 0 NOT NULL
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261229121054_ReportResponsibleDivisionPreference', N'10.0.10')
/

COMMIT
/
