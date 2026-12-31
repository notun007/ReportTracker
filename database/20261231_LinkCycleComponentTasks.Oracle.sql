ALTER TABLE "rt_tracking_obligations" ADD "component_definition_id" RAW(16)
/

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
/

CREATE INDEX "ix_rt_tracking_obligations_component_definition_id" ON "rt_tracking_obligations" ("component_definition_id")
/

ALTER TABLE "rt_tracking_obligations" ADD CONSTRAINT "fk_rt_tracking_obligations_rt_component_definitions_component_definition_id" FOREIGN KEY ("component_definition_id") REFERENCES "rt_component_definitions" ("id")
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261231155032_LinkCycleComponentTasks', N'10.0.10')
/

COMMIT
/

