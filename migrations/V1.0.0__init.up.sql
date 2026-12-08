-- V1.0.0 初始化：业务记录（TPH 单表 + jsonb 扩展槽）与平台底座表
CREATE SCHEMA IF NOT EXISTS xingchi_app;
SET search_path TO xingchi_app;

CREATE TABLE IF NOT EXISTS records (
    id uuid PRIMARY KEY,
    entity_type varchar(64) NOT NULL,
    status_code varchar(32) NOT NULL DEFAULT 'DRAFT',
    sign_entity_code varchar(32),
    project_id uuid,
    customer_id uuid,
    amount numeric(18,2) NOT NULL DEFAULT 0,
    doc_no varchar(64),
    name varchar(255),
    source_code varchar(32),
    stage_code varchar(32),
    tax_rate_code varchar(32),
    category_code varchar(32),
    recognized_amount numeric(18,2) DEFAULT 0,
    invoiced_amount numeric(18,2) DEFAULT 0,
    receivable_balance numeric(18,2) DEFAULT 0,
    written_off_amount numeric(18,2) DEFAULT 0,
    hours numeric(18,2) DEFAULT 0,
    rate numeric(18,2) DEFAULT 0,
    progress numeric(18,2) DEFAULT 0,
    contract_id uuid,
    opportunity_id uuid,
    quotation_id uuid,
    receipt_id uuid,
    invoice_id uuid,
    task_id uuid,
    subcontract_id uuid,
    owner_id varchar(128),
    manager_id varchar(128),
    user_id varchar(128),
    location varchar(255),
    material_name varchar(255),
    photo_id varchar(128),
    description text,
    cost_impact numeric(18,2) DEFAULT 0,
    vendor_name varchar(255),
    accepted boolean DEFAULT false,
    sign_date date,
    start_at timestamptz,
    end_at timestamptz,
    schedule_json text,
    claimed_amount numeric(18,2) DEFAULT 0,
    total_amount numeric(18,2) DEFAULT 0,
    expected_amount numeric(18,2) DEFAULT 0,
    converted_opportunity_id uuid,
    customer_type_code varchar(32),
    contact varchar(128),
    created_by varchar(256),
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_by varchar(256),
    updated_at timestamptz NOT NULL DEFAULT now(),
    version integer NOT NULL DEFAULT 1,
    data_json jsonb
);
CREATE INDEX IF NOT EXISTS ix_records_entity_status ON records(entity_type, status_code);
CREATE INDEX IF NOT EXISTS ix_records_creator ON records(created_by);
CREATE INDEX IF NOT EXISTS ix_records_project ON records(project_id);
CREATE INDEX IF NOT EXISTS ix_records_sign_entity ON records(sign_entity_code);

CREATE TABLE IF NOT EXISTS app_users (
    id uuid PRIMARY KEY,
    email varchar(256) NOT NULL UNIQUE,
    password varchar(256) NOT NULL,
    name varchar(128) NOT NULL,
    role_code varchar(32) NOT NULL,
    enabled boolean NOT NULL DEFAULT true
);
CREATE TABLE IF NOT EXISTS data_grants (
    id uuid PRIMARY KEY,
    entity_key varchar(64) NOT NULL,
    record_id uuid NOT NULL,
    user_email varchar(256) NOT NULL,
    UNIQUE(entity_key, record_id, user_email)
);
CREATE TABLE IF NOT EXISTS audit_logs (
    id uuid PRIMARY KEY,
    user_email varchar(256) NOT NULL,
    action varchar(64) NOT NULL,
    entity_key varchar(64) NOT NULL,
    record_id uuid NOT NULL,
    before_json jsonb,
    after_json jsonb,
    at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS dict_items (
    id uuid PRIMARY KEY,
    dict_code varchar(64) NOT NULL,
    item_code varchar(64) NOT NULL,
    item_name varchar(128) NOT NULL,
    sort integer NOT NULL DEFAULT 0,
    enabled boolean NOT NULL DEFAULT true,
    UNIQUE(dict_code, item_code)
);
CREATE TABLE IF NOT EXISTS meta_fields (
    id uuid PRIMARY KEY,
    entity_key varchar(64) NOT NULL,
    field_key varchar(64) NOT NULL,
    label varchar(128) NOT NULL,
    control varchar(32) NOT NULL DEFAULT 'text',
    dict_code varchar(64),
    lookup_entity varchar(64),
    required boolean NOT NULL DEFAULT false,
    readonly boolean NOT NULL DEFAULT false,
    rules_json text,
    sort integer NOT NULL DEFAULT 0,
    UNIQUE(entity_key, field_key)
);
CREATE TABLE IF NOT EXISTS meta_actions (
    id uuid PRIMARY KEY,
    entity_key varchar(64) NOT NULL,
    action_code varchar(64) NOT NULL,
    label varchar(128) NOT NULL,
    risk_level varchar(16) NOT NULL DEFAULT 'low',
    allow_automation boolean NOT NULL DEFAULT false,
    confirm_required boolean NOT NULL DEFAULT false,
    UNIQUE(entity_key, action_code)
);
CREATE TABLE IF NOT EXISTS number_sequences (
    id uuid PRIMARY KEY,
    doc_type varchar(16) NOT NULL,
    date_key varchar(8) NOT NULL,
    current integer NOT NULL DEFAULT 0,
    UNIQUE(doc_type, date_key)
);
CREATE TABLE IF NOT EXISTS notifications (
    id uuid PRIMARY KEY,
    user_email varchar(256) NOT NULL,
    message text NOT NULL,
    read boolean NOT NULL DEFAULT false,
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS attachments (
    id uuid PRIMARY KEY,
    entity_key varchar(64) NOT NULL,
    record_id uuid NOT NULL,
    file_name varchar(255) NOT NULL,
    path text NOT NULL,
    content_type varchar(128) NOT NULL,
    size bigint NOT NULL,
    uploaded_by varchar(256) NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now()
);
CREATE TABLE IF NOT EXISTS webhook_subscriptions (
    id uuid PRIMARY KEY,
    event varchar(64) NOT NULL,
    url text NOT NULL,
    enabled boolean NOT NULL DEFAULT true
);
CREATE TABLE IF NOT EXISTS jobs (
    id uuid PRIMARY KEY,
    name varchar(128) NOT NULL,
    cron varchar(64) NOT NULL,
    enabled boolean NOT NULL DEFAULT true,
    last_run_at timestamptz
);
CREATE TABLE IF NOT EXISTS presentation_tokens (
    id uuid PRIMARY KEY,
    project_id uuid NOT NULL,
    token varchar(128) NOT NULL UNIQUE,
    expires_at timestamptz NOT NULL,
    created_by varchar(256) NOT NULL
);
