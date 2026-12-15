ALTER TABLE "rt_cycle_rule_names" ADD "start_weekday" NUMBER(10)
/

UPDATE "rt_cycle_rule_names" SET "start_weekday" = 0 WHERE "calculation" = 2
/

ALTER TABLE "rt_cycle_rule_names" ADD CONSTRAINT "ck_rt_cycle_rule_names_weekday" CHECK (("calculation" IS NOT NULL AND "calculation" = 2 AND "frequency" = 2 AND "start_weekday" IS NOT NULL AND "start_weekday" BETWEEN 0 AND 6) OR (("calculation" IS NULL OR "calculation" <> 2) AND "start_weekday" IS NULL))
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261215125930_ConfigurableWeeklyStart', N'10.0.10')
/

COMMIT
/
