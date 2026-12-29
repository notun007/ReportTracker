DECLARE
V_COUNT INTEGER;
BEGIN
SELECT COUNT(TABLE_NAME) INTO V_COUNT from USER_TABLES where TABLE_NAME = 'rt_ef_migrations_history';
IF V_COUNT = 0 THEN
Begin
BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_ef_migrations_history" (
    "MigrationId" NVARCHAR2(150) NOT NULL,
    "ProductVersion" NVARCHAR2(32) NOT NULL,
    CONSTRAINT "PK_rt_ef_migrations_history" PRIMARY KEY ("MigrationId")
)';
END;

End;

END IF;
EXCEPTION
WHEN OTHERS THEN
    IF(SQLCODE != -942)THEN
        RAISE;
    END IF;
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_app_roles" (
    "id" RAW(16) NOT NULL,
    "name" NVARCHAR2(100) NOT NULL,
    "description" NVARCHAR2(2000),
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_app_roles_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_audit_events" (
    "id" RAW(16) NOT NULL,
    "entity_type" NVARCHAR2(2000) NOT NULL,
    "entity_id" RAW(16) NOT NULL,
    "action" NVARCHAR2(2000) NOT NULL,
    "actor_user_id" RAW(16),
    "data_json" NCLOB NOT NULL,
    "correlation_id" NVARCHAR2(2000),
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_audit_events_id" PRIMARY KEY ("id"),
    CONSTRAINT "ck_rt_audit_events_data_json" CHECK ("data_json" IS JSON)
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_calendar_links" (
    "id" RAW(16) NOT NULL,
    "tracking_obligation_id" RAW(16) NOT NULL,
    "user_id" RAW(16) NOT NULL,
    "provider" NVARCHAR2(50) NOT NULL,
    "external_event_id" NVARCHAR2(2000) NOT NULL,
    "last_synchronized_at_utc" TIMESTAMP(6) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_calendar_links_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_channel_requirements" (
    "id" RAW(16) NOT NULL,
    "tracking_obligation_id" RAW(16) NOT NULL,
    "channel" NVARCHAR2(50) NOT NULL,
    "requirement_type" NUMBER(10) NOT NULL,
    "is_fulfilled" NUMBER(1) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_channel_requirements_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_component_definitions" (
    "id" RAW(16) NOT NULL,
    "definition_version_id" RAW(16) NOT NULL,
    "name" NVARCHAR2(2000) NOT NULL,
    "description" NVARCHAR2(2000),
    "provider_division_id" RAW(16) NOT NULL,
    "primary_officer_id" RAW(16),
    "deputy_officer_id" RAW(16),
    "receiving_division_id" RAW(16) NOT NULL,
    "deadline_rule_json" NCLOB,
    "contributors_json" NCLOB,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_component_definitions_id" PRIMARY KEY ("id"),
    CONSTRAINT "ck_rt_component_definitions_contributors_json" CHECK ("contributors_json" IS NULL OR "contributors_json" IS JSON),
    CONSTRAINT "ck_rt_component_definitions_deadline_json" CHECK ("deadline_rule_json" IS NULL OR "deadline_rule_json" IS JSON)
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_correction_cases" (
    "id" RAW(16) NOT NULL,
    "report_cycle_id" RAW(16) NOT NULL,
    "original_sending_event_id" RAW(16),
    "reason_category" NVARCHAR2(2000) NOT NULL,
    "explanation" NVARCHAR2(1000),
    "affected_component_names" NVARCHAR2(2000) NOT NULL,
    "is_full_scope" NUMBER(1) NOT NULL,
    "status" NUMBER(10) NOT NULL,
    "due_at_utc" TIMESTAMP(6) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_correction_cases_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_delegations" (
    "id" RAW(16) NOT NULL,
    "owner_user_id" RAW(16) NOT NULL,
    "delegate_user_id" RAW(16) NOT NULL,
    "granted_by_user_id" RAW(16) NOT NULL,
    "effective_from_utc" TIMESTAMP(6) NOT NULL,
    "effective_to_utc" TIMESTAMP(6) NOT NULL,
    "scope" NVARCHAR2(2000),
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_delegations_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_divisions" (
    "id" RAW(16) NOT NULL,
    "code" NVARCHAR2(40) NOT NULL,
    "name" NVARCHAR2(2000) NOT NULL,
    "is_active" NUMBER(1) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_divisions_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_evidence_decisions" (
    "id" RAW(16) NOT NULL,
    "evidence_document_id" RAW(16) NOT NULL,
    "decided_by_user_id" RAW(16) NOT NULL,
    "decision" NUMBER(10) NOT NULL,
    "reason" NVARCHAR2(2000),
    "decided_at_utc" TIMESTAMP(6) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_evidence_decisions_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_evidence_documents" (
    "id" RAW(16) NOT NULL,
    "tracking_obligation_id" RAW(16),
    "sending_event_id" RAW(16),
    "extension_request_id" RAW(16),
    "purpose" NUMBER(10) NOT NULL,
    "original_file_name" NVARCHAR2(2000) NOT NULL,
    "storage_key" NVARCHAR2(2000) NOT NULL,
    "content_type" NVARCHAR2(2000) NOT NULL,
    "size_bytes" NUMBER(19) NOT NULL,
    "sha256" NVARCHAR2(2000) NOT NULL,
    "status" NUMBER(10) NOT NULL,
    "uploaded_by_user_id" RAW(16) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_evidence_documents_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_extension_decisions" (
    "id" RAW(16) NOT NULL,
    "extension_request_id" RAW(16) NOT NULL,
    "decided_by_user_id" RAW(16) NOT NULL,
    "decision" NUMBER(10) NOT NULL,
    "reason" NVARCHAR2(2000) NOT NULL,
    "decided_at_utc" TIMESTAMP(6) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_extension_decisions_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_extension_requests" (
    "id" RAW(16) NOT NULL,
    "tracking_obligation_id" RAW(16) NOT NULL,
    "original_due_at_utc" TIMESTAMP(6) NOT NULL,
    "requested_due_at_utc" TIMESTAMP(6) NOT NULL,
    "reason" NVARCHAR2(2000) NOT NULL,
    "permission_reference" NVARCHAR2(2000),
    "requested_by_user_id" RAW(16) NOT NULL,
    "approver_user_id" RAW(16) NOT NULL,
    "status" NUMBER(10) NOT NULL,
    "decided_at_utc" TIMESTAMP(6),
    "decision_reason" NVARCHAR2(2000),
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_extension_requests_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_holiday_calendars" (
    "id" RAW(16) NOT NULL,
    "name" NVARCHAR2(200) NOT NULL,
    "year" NUMBER(10) NOT NULL,
    "time_zone_id" NVARCHAR2(2000) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_holiday_calendars_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_notification_deliveries" (
    "id" RAW(16) NOT NULL,
    "notification_job_id" RAW(16) NOT NULL,
    "attempted_at_utc" TIMESTAMP(6) NOT NULL,
    "succeeded" NUMBER(1) NOT NULL,
    "provider_reference" NVARCHAR2(2000),
    "failure_reason" NVARCHAR2(2000),
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_notification_deliveries_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_notification_jobs" (
    "id" RAW(16) NOT NULL,
    "tracking_obligation_id" RAW(16) NOT NULL,
    "reminder_policy_id" RAW(16) NOT NULL,
    "logical_key" NVARCHAR2(500) NOT NULL,
    "local_date" DATE NOT NULL,
    "channel" NVARCHAR2(2000) NOT NULL,
    "recipient" NVARCHAR2(2000) NOT NULL,
    "due_at_utc" TIMESTAMP(6) NOT NULL,
    "status" NVARCHAR2(2000) NOT NULL,
    "attempt_count" NUMBER(10) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_notification_jobs_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_permissions" (
    "id" RAW(16) NOT NULL,
    "code" NVARCHAR2(100) NOT NULL,
    "name" NVARCHAR2(2000) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_permissions_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_receipt_confirmations" (
    "id" RAW(16) NOT NULL,
    "sending_event_id" RAW(16) NOT NULL,
    "acting_user_id" RAW(16) NOT NULL,
    "received_at_utc" TIMESTAMP(6) NOT NULL,
    "is_disputed" NUMBER(1) NOT NULL,
    "reason" NVARCHAR2(2000),
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_receipt_confirmations_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_reminder_policies" (
    "id" RAW(16) NOT NULL,
    "name" NVARCHAR2(2000) NOT NULL,
    "report_definition_id" RAW(16),
    "obligation_category" NVARCHAR2(2000) NOT NULL,
    "lead_days_csv" NVARCHAR2(2000) NOT NULL,
    "dispatch_time" INTERVAL DAY(0) TO SECOND(6) NOT NULL,
    "time_zone_id" NVARCHAR2(2000) NOT NULL,
    "channels_csv" NVARCHAR2(2000) NOT NULL,
    "recipients_csv" NVARCHAR2(2000) NOT NULL,
    "daily_overdue_reminders" NUMBER(1) NOT NULL,
    "working_days_csv" NVARCHAR2(2000) NOT NULL,
    "quiet_hours_start" INTERVAL DAY(0) TO SECOND(6),
    "quiet_hours_end" INTERVAL DAY(0) TO SECOND(6),
    "escalation_after_days" NUMBER(10) NOT NULL,
    "is_active" NUMBER(1) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_reminder_policies_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_reporting_frequencies" (
    "id" NUMBER(10) GENERATED BY DEFAULT ON NULL AS IDENTITY NOT NULL,
    "code" NVARCHAR2(32) NOT NULL,
    "name" NVARCHAR2(100) NOT NULL,
    "display_order" NUMBER(10) NOT NULL,
    CONSTRAINT "pk_rt_reporting_frequencies_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_responsibility_assignments" (
    "id" RAW(16) NOT NULL,
    "report_definition_id" RAW(16) NOT NULL,
    "division_id" RAW(16) NOT NULL,
    "primary_officer_id" RAW(16) NOT NULL,
    "deputy_officer_id" RAW(16),
    "responsibility_type" NVARCHAR2(2000) NOT NULL,
    "effective_from_utc" TIMESTAMP(6) NOT NULL,
    "effective_to_utc" TIMESTAMP(6),
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_responsibility_assignments_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_role_permissions" (
    "id" RAW(16) NOT NULL,
    "role_id" RAW(16) NOT NULL,
    "permission_id" RAW(16) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_role_permissions_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_schedule_presets" (
    "id" RAW(16) NOT NULL,
    "rule_code" NVARCHAR2(32) NOT NULL,
    "name" NVARCHAR2(100) NOT NULL,
    "display_order" NUMBER(10) NOT NULL,
    "version" NUMBER(10) NOT NULL,
    "months_per_period" NUMBER(10) NOT NULL,
    "period_end_days" NVARCHAR2(47) NOT NULL,
    "weekly_start_days" NVARCHAR2(35),
    "deadline_month_offset" NUMBER(10) NOT NULL,
    "fixed_deadline_day" NUMBER(10),
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_schedule_presets_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_schedule_rules" (
    "id" RAW(16) NOT NULL,
    "definition_version_id" RAW(16) NOT NULL,
    "period_convention" NVARCHAR2(2000) NOT NULL,
    "fixed_day" NUMBER(10),
    "offset_days" NUMBER(10),
    "uses_business_days" NUMBER(1) NOT NULL,
    "holiday_adjustment_authorized" NUMBER(1) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_schedule_rules_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_status_amendments" (
    "id" RAW(16) NOT NULL,
    "tracking_obligation_id" RAW(16) NOT NULL,
    "replaced_sending_event_id" RAW(16),
    "previous_status" NVARCHAR2(2000) NOT NULL,
    "replacement_status" NVARCHAR2(2000) NOT NULL,
    "reason" NVARCHAR2(2000) NOT NULL,
    "acting_user_id" RAW(16) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_status_amendments_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_submission_recipients" (
    "id" RAW(16) NOT NULL,
    "name" NVARCHAR2(250) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_submission_recipients_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_user_roles" (
    "id" RAW(16) NOT NULL,
    "user_id" RAW(16) NOT NULL,
    "role_id" RAW(16) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_user_roles_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_app_users" (
    "id" RAW(16) NOT NULL,
    "employee_id" NVARCHAR2(50) NOT NULL,
    "display_name" NVARCHAR2(2000) NOT NULL,
    "email" NVARCHAR2(320) NOT NULL,
    "mobile_number" NVARCHAR2(2000),
    "division_id" RAW(16) NOT NULL,
    "is_active" NUMBER(1) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_app_users_id" PRIMARY KEY ("id"),
    CONSTRAINT "fk_rt_app_users_rt_divisions_division_id" FOREIGN KEY ("division_id") REFERENCES "rt_divisions" ("id") ON DELETE CASCADE
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_teams" (
    "id" RAW(16) NOT NULL,
    "name" NVARCHAR2(2000) NOT NULL,
    "division_id" RAW(16) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_teams_id" PRIMARY KEY ("id"),
    CONSTRAINT "fk_rt_teams_rt_divisions_division_id" FOREIGN KEY ("division_id") REFERENCES "rt_divisions" ("id") ON DELETE CASCADE
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_holiday_dates" (
    "id" RAW(16) NOT NULL,
    "holiday_calendar_id" RAW(16) NOT NULL,
    "date" DATE NOT NULL,
    "name" NVARCHAR2(2000) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_holiday_dates_id" PRIMARY KEY ("id"),
    CONSTRAINT "fk_rt_holiday_dates_rt_holiday_calendars_holiday_calendar_id" FOREIGN KEY ("holiday_calendar_id") REFERENCES "rt_holiday_calendars" ("id") ON DELETE CASCADE
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_report_definitions" (
    "id" RAW(16) NOT NULL,
    "code" NVARCHAR2(40) NOT NULL,
    "name" NVARCHAR2(2000) NOT NULL,
    "description" NVARCHAR2(2000),
    "owner_division_id" RAW(16) NOT NULL,
    "submitting_division_id" RAW(16),
    "receiving_division_id" RAW(16),
    "bb_recipient" NVARCHAR2(2000) NOT NULL,
    "submission_recipient_id" RAW(16),
    "instruction_reference" NVARCHAR2(2000),
    "is_active" NUMBER(1) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_report_definitions_id" PRIMARY KEY ("id"),
    CONSTRAINT "fk_rt_report_definitions_rt_divisions_owner_division_id" FOREIGN KEY ("owner_division_id") REFERENCES "rt_divisions" ("id"),
    CONSTRAINT "fk_rt_report_definitions_rt_divisions_receiving_division_id" FOREIGN KEY ("receiving_division_id") REFERENCES "rt_divisions" ("id"),
    CONSTRAINT "fk_rt_report_definitions_rt_divisions_submitting_division_id" FOREIGN KEY ("submitting_division_id") REFERENCES "rt_divisions" ("id"),
    CONSTRAINT "fk_rt_report_definitions_rt_submission_recipients_submission_recipient_id" FOREIGN KEY ("submission_recipient_id") REFERENCES "rt_submission_recipients" ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_submission_recipient_departments" (
    "id" RAW(16) NOT NULL,
    "submission_recipient_id" RAW(16) NOT NULL,
    "name" NVARCHAR2(150) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_submission_recipient_departments_id" PRIMARY KEY ("id"),
    CONSTRAINT "fk_rt_submission_recipient_departments_rt_submission_recipients_submission_recipient_id" FOREIGN KEY ("submission_recipient_id") REFERENCES "rt_submission_recipients" ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_local_credentials" (
    "id" RAW(16) NOT NULL,
    "user_id" RAW(16) NOT NULL,
    "password_hash" NVARCHAR2(2000) NOT NULL,
    "failed_attempts" NUMBER(10) NOT NULL,
    "locked_until_utc" TIMESTAMP(6),
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_local_credentials_id" PRIMARY KEY ("id"),
    CONSTRAINT "fk_rt_local_credentials_rt_app_users_user_id" FOREIGN KEY ("user_id") REFERENCES "rt_app_users" ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_definition_versions" (
    "id" RAW(16) NOT NULL,
    "report_definition_id" RAW(16) NOT NULL,
    "version_number" NUMBER(10) NOT NULL,
    "effective_from" DATE NOT NULL,
    "effective_to" DATE,
    "frequency" NUMBER(10) NOT NULL,
    "due_time" INTERVAL DAY(0) TO SECOND(6) NOT NULL,
    "component_deadline_offset_days" NUMBER(10) NOT NULL,
    "time_zone_id" NVARCHAR2(64) NOT NULL,
    "schedule_rule_json" NCLOB,
    "receipt_confirmation_required" NUMBER(1) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_definition_versions_id" PRIMARY KEY ("id"),
    CONSTRAINT "ck_rt_definition_versions_schedule_json" CHECK ("schedule_rule_json" IS NULL OR "schedule_rule_json" IS JSON),
    CONSTRAINT "fk_rt_definition_versions_rt_report_definitions_report_definition_id" FOREIGN KEY ("report_definition_id") REFERENCES "rt_report_definitions" ("id") ON DELETE CASCADE
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_report_cycles" (
    "id" RAW(16) NOT NULL,
    "report_definition_id" RAW(16) NOT NULL,
    "definition_version_id" RAW(16) NOT NULL,
    "period_key" NVARCHAR2(80) NOT NULL,
    "period_label" NVARCHAR2(2000) NOT NULL,
    "period_start" DATE NOT NULL,
    "period_end" DATE NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_report_cycles_id" PRIMARY KEY ("id"),
    CONSTRAINT "fk_rt_report_cycles_rt_report_definitions_report_definition_id" FOREIGN KEY ("report_definition_id") REFERENCES "rt_report_definitions" ("id") ON DELETE CASCADE
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_report_submission_departments" (
    "report_definition_id" RAW(16) NOT NULL,
    "department_id" RAW(16) NOT NULL,
    CONSTRAINT "pk_rt_report_submission_departments_report_definition_id_department_id" PRIMARY KEY ("report_definition_id", "department_id"),
    CONSTRAINT "fk_rt_report_submission_departments_rt_report_definitions_report_definition_id" FOREIGN KEY ("report_definition_id") REFERENCES "rt_report_definitions" ("id") ON DELETE CASCADE,
    CONSTRAINT "fk_rt_report_submission_departments_rt_submission_recipient_departments_department_id" FOREIGN KEY ("department_id") REFERENCES "rt_submission_recipient_departments" ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_tracking_obligations" (
    "id" RAW(16) NOT NULL,
    "contributors_json" NCLOB,
    "is_required" NUMBER(1) DEFAULT 1 NOT NULL,
    "report_cycle_id" RAW(16) NOT NULL,
    "parent_obligation_id" RAW(16),
    "correction_case_id" RAW(16),
    "type" NUMBER(10) NOT NULL,
    "name" NVARCHAR2(250) NOT NULL,
    "accountable_division_id" RAW(16) NOT NULL,
    "receiving_division_id" RAW(16),
    "primary_officer_id" RAW(16),
    "deputy_officer_id" RAW(16),
    "recipient" NVARCHAR2(2000) NOT NULL,
    "original_due_at_utc" TIMESTAMP(6) NOT NULL,
    "effective_due_at_utc" TIMESTAMP(6) NOT NULL,
    "sending_status" NUMBER(10) NOT NULL,
    "receipt_status" NUMBER(10) NOT NULL,
    "evidence_status" NUMBER(10) NOT NULL,
    "correction_status" NUMBER(10) NOT NULL,
    "exception_status" NUMBER(10) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_tracking_obligations_id" PRIMARY KEY ("id"),
    CONSTRAINT "ck_rt_tracking_obligations_contributors_json" CHECK ("contributors_json" IS NULL OR "contributors_json" IS JSON),
    CONSTRAINT "fk_rt_tracking_obligations_rt_divisions_accountable_division_id" FOREIGN KEY ("accountable_division_id") REFERENCES "rt_divisions" ("id"),
    CONSTRAINT "fk_rt_tracking_obligations_rt_divisions_receiving_division_id" FOREIGN KEY ("receiving_division_id") REFERENCES "rt_divisions" ("id"),
    CONSTRAINT "fk_rt_tracking_obligations_rt_report_cycles_report_cycle_id" FOREIGN KEY ("report_cycle_id") REFERENCES "rt_report_cycles" ("id")
)';
END;
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_sending_events" (
    "id" RAW(16) NOT NULL,
    "tracking_obligation_id" RAW(16) NOT NULL,
    "acting_user_id" RAW(16) NOT NULL,
    "actual_sent_at_utc" TIMESTAMP(6) NOT NULL,
    "recipient" NVARCHAR2(2000) NOT NULL,
    "channel" NVARCHAR2(2000) NOT NULL,
    "reference" NVARCHAR2(2000),
    "is_partial" NUMBER(1) NOT NULL,
    "scope_names" NVARCHAR2(2000),
    "tracking_remarks" NVARCHAR2(1000),
    "is_reversed" NUMBER(1) NOT NULL,
    "created_at_utc" TIMESTAMP(6) NOT NULL,
    "updated_at_utc" TIMESTAMP(6),
    "row_version" RAW(8) NOT NULL,
    CONSTRAINT "pk_rt_sending_events_id" PRIMARY KEY ("id"),
    CONSTRAINT "fk_rt_sending_events_rt_tracking_obligations_tracking_obligation_id" FOREIGN KEY ("tracking_obligation_id") REFERENCES "rt_tracking_obligations" ("id")
)';
END;
/

CREATE UNIQUE INDEX "uq_rt_app_roles_name" ON "rt_app_roles" ("name")
/

CREATE INDEX "ix_rt_app_users_division_id" ON "rt_app_users" ("division_id")
/

CREATE UNIQUE INDEX "uq_rt_app_users_email" ON "rt_app_users" ("email")
/

CREATE UNIQUE INDEX "uq_rt_app_users_employee_id" ON "rt_app_users" ("employee_id")
/

CREATE UNIQUE INDEX "uq_rt_calendar_links_tracking_obligation_id_user_id_provider" ON "rt_calendar_links" ("tracking_obligation_id", "user_id", "provider")
/

CREATE UNIQUE INDEX "uq_rt_channel_requirements_tracking_obligation_id_channel" ON "rt_channel_requirements" ("tracking_obligation_id", "channel")
/

CREATE UNIQUE INDEX "uq_rt_definition_versions_report_definition_id_version_number" ON "rt_definition_versions" ("report_definition_id", "version_number")
/

CREATE UNIQUE INDEX "uq_rt_divisions_code" ON "rt_divisions" ("code")
/

CREATE UNIQUE INDEX "uq_rt_holiday_calendars_name_year" ON "rt_holiday_calendars" ("name", "year")
/

CREATE UNIQUE INDEX "uq_rt_holiday_dates_holiday_calendar_id_date" ON "rt_holiday_dates" ("holiday_calendar_id", "date")
/

CREATE UNIQUE INDEX "uq_rt_local_credentials_user_id" ON "rt_local_credentials" ("user_id")
/

CREATE UNIQUE INDEX "uq_rt_notification_jobs_logical_key" ON "rt_notification_jobs" ("logical_key")
/

CREATE UNIQUE INDEX "uq_rt_permissions_code" ON "rt_permissions" ("code")
/

CREATE UNIQUE INDEX "uq_rt_report_cycles_report_definition_id_period_key" ON "rt_report_cycles" ("report_definition_id", "period_key")
/

CREATE INDEX "ix_rt_report_definitions_owner_division_id" ON "rt_report_definitions" ("owner_division_id")
/

CREATE INDEX "ix_rt_report_definitions_receiving_division_id" ON "rt_report_definitions" ("receiving_division_id")
/

CREATE INDEX "ix_rt_report_definitions_submission_recipient_id" ON "rt_report_definitions" ("submission_recipient_id")
/

CREATE INDEX "ix_rt_report_definitions_submitting_division_id" ON "rt_report_definitions" ("submitting_division_id")
/

CREATE UNIQUE INDEX "uq_rt_report_definitions_code" ON "rt_report_definitions" ("code")
/

CREATE INDEX "ix_rt_report_submission_departments_department_id" ON "rt_report_submission_departments" ("department_id")
/

CREATE UNIQUE INDEX "uq_rt_reporting_frequencies_code" ON "rt_reporting_frequencies" ("code")
/

CREATE UNIQUE INDEX "uq_rt_role_permissions_role_id_permission_id" ON "rt_role_permissions" ("role_id", "permission_id")
/

CREATE UNIQUE INDEX "uq_rt_schedule_presets_rule_code_version" ON "rt_schedule_presets" ("rule_code", "version")
/

CREATE INDEX "ix_rt_sending_events_tracking_obligation_id" ON "rt_sending_events" ("tracking_obligation_id")
/

CREATE UNIQUE INDEX "uq_rt_submission_recipient_departments_submission_recipient_id_name" ON "rt_submission_recipient_departments" ("submission_recipient_id", "name")
/

CREATE UNIQUE INDEX "uq_rt_submission_recipients_name" ON "rt_submission_recipients" ("name")
/

CREATE INDEX "ix_rt_teams_division_id" ON "rt_teams" ("division_id")
/

CREATE INDEX "ix_rt_tracking_obligations_accountable_division_id" ON "rt_tracking_obligations" ("accountable_division_id")
/

CREATE INDEX "ix_rt_tracking_obligations_receiving_division_id" ON "rt_tracking_obligations" ("receiving_division_id")
/

CREATE INDEX "ix_rt_tracking_obligations_report_cycle_id" ON "rt_tracking_obligations" ("report_cycle_id")
/

CREATE UNIQUE INDEX "uq_rt_user_roles_user_id_role_id" ON "rt_user_roles" ("user_id", "role_id")
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261116073554_OracleInitialCreate', N'10.0.10')
/

ALTER TABLE "rt_report_definitions" ADD "report_type_id" NUMBER(10) DEFAULT 2 NOT NULL
/

BEGIN
EXECUTE IMMEDIATE 'CREATE TABLE
"rt_report_types" (
    "id" NUMBER(10) GENERATED BY DEFAULT ON NULL AS IDENTITY NOT NULL,
    "name" NVARCHAR2(50) NOT NULL,
    CONSTRAINT "pk_rt_report_types_id" PRIMARY KEY ("id")
)';
END;
/

BEGIN
INSERT INTO "rt_report_types" ("id", "name")
VALUES (1, N'RIT');
INSERT INTO "rt_report_types" ("id", "name")
VALUES (2, N'None RIT');
END;
/

CREATE INDEX "ix_rt_report_definitions_report_type_id" ON "rt_report_definitions" ("report_type_id")
/

ALTER TABLE "rt_report_definitions" ADD CONSTRAINT "fk_rt_report_definitions_rt_report_types_report_type_id" FOREIGN KEY ("report_type_id") REFERENCES "rt_report_types" ("id")
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261117041357_AddReportType', N'10.0.10')
/

DECLARE
    duplicate_count NUMBER;
BEGIN
    SELECT COUNT(*) INTO duplicate_count
    FROM (
        SELECT "report_definition_id", "period_start"
        FROM "rt_report_cycles"
        GROUP BY "report_definition_id", "period_start"
        HAVING COUNT(*) > 1
    );
    IF duplicate_count > 0 THEN
        RAISE_APPLICATION_ERROR(-20001, 'Duplicate report-cycle period_start values exist. Resolve them before applying this migration.');
    END IF;

    SELECT COUNT(*) INTO duplicate_count
    FROM (
        SELECT "report_definition_id", "period_end"
        FROM "rt_report_cycles"
        GROUP BY "report_definition_id", "period_end"
        HAVING COUNT(*) > 1
    );
    IF duplicate_count > 0 THEN
        RAISE_APPLICATION_ERROR(-20002, 'Duplicate report-cycle period_end values exist. Resolve them before applying this migration.');
    END IF;
END;
/

CREATE UNIQUE INDEX "uq_rt_report_cycles_report_definition_id_period_end" ON "rt_report_cycles" ("report_definition_id", "period_end")
/

CREATE UNIQUE INDEX "uq_rt_report_cycles_report_definition_id_period_start" ON "rt_report_cycles" ("report_definition_id", "period_start")
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261118145639_PreventDuplicateReportCycleDates', N'10.0.10')
/

ALTER TABLE "rt_tracking_obligations" RENAME COLUMN "primary_officer_id" TO "primary_assignee_id"
/

ALTER TABLE "rt_tracking_obligations" RENAME COLUMN "deputy_officer_id" TO "alternate_assignee_id"
/

UPDATE "rt_reminder_policies"
SET "recipients_csv" = REGEXP_REPLACE("recipients_csv",
    '(^|,)([[:space:]]*)Deputy([[:space:]]*)(,|$)', '\1\2Alternate\3\4', 1, 0, 'i')
WHERE REGEXP_LIKE("recipients_csv", '(^|,)[[:space:]]*Deputy[[:space:]]*(,|$)', 'i')
/

ALTER TABLE "rt_responsibility_assignments" RENAME COLUMN "primary_officer_id" TO "primary_assignee_id"
/

ALTER TABLE "rt_responsibility_assignments" RENAME COLUMN "deputy_officer_id" TO "alternate_assignee_id"
/

ALTER TABLE "rt_component_definitions" RENAME COLUMN "primary_officer_id" TO "primary_assignee_id"
/

ALTER TABLE "rt_component_definitions" RENAME COLUMN "deputy_officer_id" TO "alternate_assignee_id"
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261120185023_RenameAssignmentAssignees', N'10.0.10')
/

ALTER TABLE "rt_user_roles" ADD "is_active" NUMBER(1) DEFAULT 1 NOT NULL
/

ALTER TABLE "rt_app_roles" ADD "code" NVARCHAR2(64)
/

UPDATE "rt_app_roles" SET "code" = 'ROLE_' || RAWTOHEX("id") WHERE "code" IS NULL
/

declare
   l_nullable user_tab_columns.nullable % type;
begin
   select nullable into l_nullable
   from user_tab_columns
  where table_name = 'rt_app_roles'
  and column_name = 'code'
;
   if l_nullable = 'N' then
        EXECUTE IMMEDIATE 'ALTER TABLE "rt_app_roles" MODIFY "code"  ';
 else
        EXECUTE IMMEDIATE 'ALTER TABLE "rt_app_roles" MODIFY "code"  NOT NULL';
 end if;
end;
/

ALTER TABLE "rt_app_roles" ADD "is_active" NUMBER(1) DEFAULT 1 NOT NULL
/

ALTER TABLE "rt_app_roles" ADD "is_system" NUMBER(1) DEFAULT 0 NOT NULL
/

CREATE UNIQUE INDEX "uq_rt_app_roles_code" ON "rt_app_roles" ("code")
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261120215420_ScopedAccessManagement', N'10.0.10')
/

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
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Administration', p."description" = 'Maintain roles and assign permissions to users.', p."global_only" = 1
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage roles and access', 'Administration', 'Maintain roles and assign permissions to users.', 1, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'administration.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Administration', p."description" = 'Manage recipients, frequencies, cycle presets and global automation.', p."global_only" = 1
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage reference data and automation', 'Administration', 'Manage recipients, frequencies, cycle presets and global automation.', 1, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'reports.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Create and maintain report definitions.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage report definitions', 'Report configuration', 'Create and maintain report definitions.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'cycles.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Create and generate reporting cycles.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage reporting cycles', 'Report configuration', 'Create and generate reporting cycles.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'components.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Define components and preparing divisions.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Define components', 'Report configuration', 'Define components and preparing divisions.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'component.teams.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Manage teams across preparing divisions. Team members must belong to the component''s preparing division.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage component teams', 'Report configuration', 'Manage teams across preparing divisions. Team members must belong to the component''s preparing division.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'responsibilities.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Report configuration', p."description" = 'Manage coordinating, receiving and final submitting assignments.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Assign report responsibilities', 'Report configuration', 'Manage coordinating, receiving and final submitting assignments.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'reports.monitor' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'View reporting tasks and status.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Monitor reports', 'Monitoring and review', 'View reporting tasks and status.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'reports.coordinate' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'View report profiles, recipients, cycles, handovers, submissions and extensions.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'View reporting activity', 'Monitoring and review', 'View report profiles, recipients, cycles, handovers, submissions and extensions.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'evidence.review' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'Review evidence while retaining the existing self-review restrictions.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Review evidence', 'Monitoring and review', 'Review evidence while retaining the existing self-review restrictions.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'extensions.review' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'Approve or reject extension requests.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Review deadline extensions', 'Monitoring and review', 'Approve or reject extension requests.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'reminders.manage' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Monitoring and review', p."description" = 'Configure report reminder policies.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Manage report reminders', 'Monitoring and review', 'Configure report reminder policies.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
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
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Additional access', p."description" = 'View tracking records, including work assigned to other users.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Read tracking records', 'Additional access', 'View tracking records, including work assigned to other users.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
/

MERGE INTO "rt_permissions" p
USING (SELECT 'tracking.record' AS permission_code FROM dual) seed ON (p."code" = seed.permission_code)
WHEN MATCHED THEN UPDATE SET p."group_name" = 'Additional access', p."description" = 'Record tracking submissions under the explicit override permission.', p."global_only" = 0
WHEN NOT MATCHED THEN INSERT ("id", "code", "name", "group_name", "description", "global_only", "created_at_utc", "row_version")
VALUES (SYS_GUID(), seed.permission_code, 'Record tracking submissions', 'Additional access', 'Record tracking submissions under the explicit override permission.', 0, SYS_EXTRACT_UTC(SYSTIMESTAMP), HEXTORAW('0000000000000000'))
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

UPDATE "rt_app_roles" SET "description" = COALESCE("description", N'Manage component teams and view reporting activity.')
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

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261202133739_RemoveUserRoleScope', N'10.0.10')
/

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

ALTER TABLE "rt_report_definitions" ADD "use_same_responsible_division" NUMBER(1) DEFAULT 0 NOT NULL
/

INSERT INTO "rt_ef_migrations_history" ("MigrationId", "ProductVersion")
VALUES (N'20261229121054_ReportResponsibleDivisionPreference', N'10.0.10')
/

COMMIT
/
