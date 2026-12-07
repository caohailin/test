# 星驰会展运营管理平台

以项目（活动）为核心，串起「线索 → 商机 → 报价 → 合同 → 立项 → 交付 → 开票 → 收款 → 核销」收入主链，并以元数据驱动、后端强制数据权限、业财一体实时损益为底座。

**强制开发约束**：[`DEV_BOUNDARY_RULES.md`](./DEV_BOUNDARY_RULES.md)（AI 与本仓所有开发者必须遵守）。

## 一期交付范围

- Web 管理后台（**纯静态前端**，无需 Node.js）
- Android 现场端（uni-app，后续迭代；本期不创建桌面客户端）

## 版本锁定（实现阶段确认项）

| 组件 | 版本 |
|---|---|
| .NET SDK / 目标框架 | 9.0.321 SDK / `net8.0`（LTS） |
| PostgreSQL | 服务端由部署环境决定 |
| Entity Framework Core | 8.0.11 |
| Npgsql.EntityFrameworkCore.PostgreSQL | 8.0.11 |
| Layui（纯静态 UI 库，本地 vendor） | 2.9.27 |

> 2026-12-07 用户决策变更：前端由 Vue 3 + Vite + TypeScript 改为纯静态 HTML/CSS/原生 JS + Layui，不安装 Node.js。详见 `DEV_BOUNDARY_RULES.md` 第 13 节。

## 目录结构

```
src/backend/
  Xingchi.Api/            接入层：Web API、Controllers、配置
  Xingchi.Application/    应用服务层：服务接口（权限、元数据）
  Xingchi.Domain/         领域层：实体、状态机、服务接口
  Xingchi.Infrastructure/ 平台底座 + 数据层：EF Core、编号服务、权限、元数据、迁移
  Xingchi.Shared/         共享常量、枚举、响应包装
src/frontend/xingchi-web/
  index.html              管理后台入口（直接双击打开即可）
  css/app.css             布局样式
  js/api.js               原生 fetch API 封装
  js/app.js               主链看板 + 元数据驱动表单渲染
  vendor/layui/           Layui 2.9.27 本地资源（离线可用）
```

依赖方向：Api → Application / Infrastructure / Shared；Application → Domain / Shared；Infrastructure → Application / Domain / Shared。业务模块不自建附件、日志、消息等公共能力。

## 本地运行

### 1. 数据库

PostgreSQL 连接串（本地开发写在 `src/backend/Xingchi.Api/appsettings.Development.json`，该文件已被 git 忽略）：

```
Host=localhost;Database=xingchi;Username=postgres;Password=wanwdbb123.;Port=5432
```

生产/共享环境请通过环境变量 `ConnectionStrings__DefaultConnection` 注入，不要把密码提交到仓库。

### 2. 后端

```bash
dotnet restore src/backend/Xingchi.sln
dotnet build  src/backend/Xingchi.sln
dotnet tool install --global dotnet-ef --version 8.0.11
dotnet ef database update --project src/backend/Xingchi.Infrastructure --startup-project src/backend/Xingchi.Api
dotnet run --project src/backend/Xingchi.Api
```

API 启动后：`http://localhost:5080`，Swagger 在 `/swagger`，健康检查 `/health`。

迁移脚本：`InitialCreate`（DDL）+ `SeedDictionaries`（DML 回填字典与合同元数据声明），均配套 `Down()` 回滚。

### 3. 前端

**无需安装任何东西**，直接用浏览器打开：

```
src/frontend/xingchi-web/index.html
```

也可以用任意静态服务器托管该目录（如 IIS、nginx、`python -m http.server`）。前端通过 `js/api.js` 中的 `baseUrl` 调用后端 API，默认 `http://localhost:5080`；开发环境后端已放宽 CORS，生产环境需按实际域名收紧。

页面功能：
- 经营看板：三条主链、单据示例表
- 业务主链：状态机与主链说明
- 元数据表单：从 `/api/metadata/Contract` 拉取声明动态渲染字段，从 `/api/dictionary/{code}` 拉取字典项，前端不硬编码字段与字典名称

## 已落地的核心规则

- 单据统一状态机 + 反审核统一回草稿（`DocumentStatus`）
- 记账类单据签约主体必填、字典字段存编码（`AccountingDocumentBase`、`DictionaryCodes`）
- 独立编号服务，乐观并发防重号（`NumberService`）
- 表单/字段/操作元数据注册与后端校验（`MetadataService` + 种子迁移）
- 后端强制数据权限：可见性 = 角色范围 ∩（授权列表 ∪ 创建者）（`PermissionService`）

## 验收自查

每次交付前对照 `DEV_BOUNDARY_RULES.md` 第 10 节 B/C/D 全部验收项。
