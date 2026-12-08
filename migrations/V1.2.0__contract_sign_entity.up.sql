-- V1.2.0：签约主体存编码（DDL + DML 回填）
-- 遵循“先兼容后收紧”：先加可空列，回填存量，再发代码；确认无遗留后才可执行下方的 SET NOT NULL。
SET search_path TO xingchi_app;

ALTER TABLE records ADD COLUMN IF NOT EXISTS sign_entity_code varchar(32) NULL;

-- 存量回填：按原文本字段映射到字典编码
UPDATE records
SET sign_entity_code = CASE sign_entity_name
    WHEN '星驰会展' THEN 'XC_EXPO'
    WHEN '星驰文化传播' THEN 'XC_CULTURE'
END
WHERE sign_entity_code IS NULL AND sign_entity_name IS NOT NULL;

-- 记账类单据回填后仍为空的记录需人工确认，不得直接收紧
-- SELECT entity_type, count(*) FROM records
-- WHERE entity_type IN ('Contract','Invoice','Receipt','Payment','Subcontract','PurchaseOrder','Expense')
--   AND sign_entity_code IS NULL GROUP BY entity_type;

-- 确认无遗留后执行（幂等，可重复执行）：
-- ALTER TABLE records ALTER COLUMN sign_entity_code SET NOT NULL;
