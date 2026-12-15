ALTER TABLE "rt_definition_versions" ADD "cycle_rule_name_id" RAW(16)
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_cycle_rule_names" (
    "id" RAW(16) NOT NULL,
    "frequency" NUMBER(10) NOT NULL,
    "name" NVARCHAR2(100) NOT NULL,
    "normalized_name" NVARCHAR2(100) NOT NULL,
    "calculation" NUMBER(10),
    CONSTRAINT "pk_rt_cycle_rule_names_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
INSERT INTO "rt_cycle_rule_names" ("id", "calculation", "frequency", "name", "normalized_name")
VALUES (HEXTORAW('57E704FA1BE373468CDF2DFA379045D6'), 2, 2, N'Sunday Rule', N'SUNDAY RULE');
END;
/

CREATE INDEX "ix_rt_definition_versions_cycle_rule_name_id" ON "rt_definition_versions" ("cycle_rule_name_id")
/

CREATE UNIQUE INDEX "uq_rt_cycle_rule_names_frequency_normalized_name" ON "rt_cycle_rule_names" ("frequency", "normalized_name")
/

ALTER TABLE "rt_definition_versions" ADD CONSTRAINT "fk_rt_definition_versions_rt_cycle_rule_names_cycle_rule_name_id" FOREIGN KEY ("cycle_rule_name_id") REFERENCES "rt_cycle_rule_names" ("id")
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261213131242_NamedCycleRules', N'10.0.10')
/

COMMIT
/
