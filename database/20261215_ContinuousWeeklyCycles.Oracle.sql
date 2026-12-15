ALTER TABLE "rt_cycle_rule_names" DROP CONSTRAINT "ck_rt_cycle_rule_names_weekday"
/

ALTER TABLE "rt_cycle_rule_names" ADD "days_after_start" NUMBER(10)
/

UPDATE "rt_cycle_rule_names" SET "days_after_start" = 6 WHERE "calculation" = 2
/

ALTER TABLE "rt_cycle_rule_names" ADD CONSTRAINT "ck_rt_cycle_rule_names_weekday" CHECK (("calculation" IS NOT NULL AND "calculation" = 2 AND "frequency" = 2 AND "start_weekday" IS NOT NULL AND "start_weekday" BETWEEN 0 AND 6 AND "days_after_start" IS NOT NULL AND "days_after_start" BETWEEN 0 AND 365) OR (("calculation" IS NULL OR "calculation" <> 2) AND "start_weekday" IS NULL AND "days_after_start" IS NULL))
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261215133834_ContinuousWeeklyCycles', N'10.0.10')
/

COMMIT
/
