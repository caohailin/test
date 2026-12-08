-- 回滚 V1.2.0：删除列前先备份（延迟清理策略）
SET search_path TO xingchi_app;

CREATE TABLE IF NOT EXISTS records_sign_entity_backup AS
SELECT id, sign_entity_code FROM records WHERE sign_entity_code IS NOT NULL;

ALTER TABLE records DROP COLUMN IF EXISTS sign_entity_code;
