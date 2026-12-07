using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Xingchi.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// DML 回填：字典项 + 销售合同元数据声明（BR-4-07 / BR-4-12 / BR-9-01）。
    /// 使用固定 GUID 保证可重复执行语义与回滚可预测。
    /// </summary>
    public partial class SeedDictionaries : Migration
    {
        private static readonly DateTime SeedTime = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "dictionary_items",
                columns: new[] { "Id", "DictCode", "ItemCode", "ItemName", "SortOrder", "Enabled", "CreatedAt", "CreatedBy", "IsDeleted" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), "legal_entity", "XC_EXPO", "星驰会展", 1, true, SeedTime, "system", false },
                    { new Guid("10000000-0000-0000-0000-000000000002"), "legal_entity", "XC_CULTURE", "星驰文化传播", 2, true, SeedTime, "system", false },
                    { new Guid("10000000-0000-0000-0000-000000000003"), "tax_rate", "6", "6%", 1, true, SeedTime, "system", false },
                    { new Guid("10000000-0000-0000-0000-000000000004"), "tax_rate", "13", "13%", 2, true, SeedTime, "system", false },
                    { new Guid("10000000-0000-0000-0000-000000000005"), "document_status", "DRAFT", "草稿", 1, true, SeedTime, "system", false },
                    { new Guid("10000000-0000-0000-0000-000000000006"), "document_status", "SUBMITTED", "已提交", 2, true, SeedTime, "system", false },
                    { new Guid("10000000-0000-0000-0000-000000000007"), "document_status", "REVIEWING", "审核中", 3, true, SeedTime, "system", false },
                    { new Guid("10000000-0000-0000-0000-000000000008"), "document_status", "EFFECTIVE", "已生效", 4, true, SeedTime, "system", false }
                });

            var metadataId = new Guid("20000000-0000-0000-0000-000000000001");
            migrationBuilder.InsertData(
                table: "entity_metadata",
                columns: new[] { "Id", "EntityKey", "Title", "Description", "CreatedAt", "CreatedBy", "IsDeleted" },
                values: new object[] { metadataId, "Contract", "销售合同", "销售合同表单声明（清单 4-1）", SeedTime, "system", false });

            migrationBuilder.InsertData(
                table: "field_metadata",
                columns: new[] { "Id", "EntityMetadataId", "Key", "Label", "Control", "Required", "Readonly", "DictCode", "RulesJson", "SortOrder", "IsAudit", "CreatedAt", "CreatedBy", "IsDeleted" },
                values: new object[,]
                {
                    { new Guid("30000000-0000-0000-0000-000000000001"), metadataId, "contract_no", "合同编号", "text", false, true, null, "[]", 1, false, SeedTime, "system", false },
                    { new Guid("30000000-0000-0000-0000-000000000002"), metadataId, "customer_id", "客户", "lookup", true, false, null, "[]", 2, false, SeedTime, "system", false },
                    { new Guid("30000000-0000-0000-0000-000000000003"), metadataId, "sign_entity", "签约主体", "select", true, false, "legal_entity", "[]", 3, true, SeedTime, "system", false },
                    { new Guid("30000000-0000-0000-0000-000000000004"), metadataId, "amount", "合同金额", "number", false, false, null, "[\"min:0\"]", 4, true, SeedTime, "system", false },
                    { new Guid("30000000-0000-0000-0000-000000000005"), metadataId, "tax_rate", "税率", "select", false, false, "tax_rate", "[]", 5, false, SeedTime, "system", false },
                    { new Guid("30000000-0000-0000-0000-000000000006"), metadataId, "sign_date", "签订日期", "date", false, false, null, "[]", 6, false, SeedTime, "system", false }
                });

            migrationBuilder.InsertData(
                table: "action_metadata",
                columns: new[] { "Id", "EntityMetadataId", "Key", "Risk", "CreatedAt", "CreatedBy", "IsDeleted" },
                values: new object[,]
                {
                    { new Guid("40000000-0000-0000-0000-000000000001"), metadataId, "submit", 1, SeedTime, "system", false },
                    { new Guid("40000000-0000-0000-0000-000000000002"), metadataId, "audit", 1, SeedTime, "system", false },
                    { new Guid("40000000-0000-0000-0000-000000000003"), metadataId, "reverse_audit", 2, SeedTime, "system", false },
                    { new Guid("40000000-0000-0000-0000-000000000004"), metadataId, "void", 2, SeedTime, "system", false }
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(table: "action_metadata", keyColumn: "Id", keyValue: new Guid("40000000-0000-0000-0000-000000000001"));
            migrationBuilder.DeleteData(table: "action_metadata", keyColumn: "Id", keyValue: new Guid("40000000-0000-0000-0000-000000000002"));
            migrationBuilder.DeleteData(table: "action_metadata", keyColumn: "Id", keyValue: new Guid("40000000-0000-0000-0000-000000000003"));
            migrationBuilder.DeleteData(table: "action_metadata", keyColumn: "Id", keyValue: new Guid("40000000-0000-0000-0000-000000000004"));
            migrationBuilder.DeleteData(table: "field_metadata", keyColumn: "Id", keyValue: new Guid("30000000-0000-0000-0000-000000000001"));
            migrationBuilder.DeleteData(table: "field_metadata", keyColumn: "Id", keyValue: new Guid("30000000-0000-0000-0000-000000000002"));
            migrationBuilder.DeleteData(table: "field_metadata", keyColumn: "Id", keyValue: new Guid("30000000-0000-0000-0000-000000000003"));
            migrationBuilder.DeleteData(table: "field_metadata", keyColumn: "Id", keyValue: new Guid("30000000-0000-0000-0000-000000000004"));
            migrationBuilder.DeleteData(table: "field_metadata", keyColumn: "Id", keyValue: new Guid("30000000-0000-0000-0000-000000000005"));
            migrationBuilder.DeleteData(table: "field_metadata", keyColumn: "Id", keyValue: new Guid("30000000-0000-0000-0000-000000000006"));
            migrationBuilder.DeleteData(table: "entity_metadata", keyColumn: "Id", keyValue: new Guid("20000000-0000-0000-0000-000000000001"));
            for (var i = 1; i <= 8; i++)
                migrationBuilder.DeleteData(table: "dictionary_items", keyColumn: "Id", keyValue: new Guid($"10000000-0000-0000-0000-00000000000{i}"));
        }
    }
}
