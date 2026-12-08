# 星驰会展运营管理平台

基于《星驰会展运营管理平台 开发文档》V1.0 与 `开发边界约束文件.md` 实现的 .NET 9 Web 应用。

## 快速运行

```bash
dotnet build Xingchi.sln
dotnet run --project src/Xingchi.Api/Xingchi.Api.csproj --urls http://127.0.0.1:5088
```

浏览器打开 `http://127.0.0.1:5088`。演示账号密码均为 `123456`：

| 账号 | 角色 |
|---|---|
| `admin@xc.com` | 管理员 |
| `sales@xc.com` | 销售 |
| `pm@xc.com` | 项目经理 |
| `finance@xc.com` | 财务 |
| `field@xc.com` | 现场执行 |

未配置 `ConnectionStrings:Default` 时使用 EF Core InMemory（便于本地直接运行）；配置 PostgreSQL 连接串后切换为 Npgsql。生产环境请替换 `Jwt:Key`。

## 工程结构

- `src/Xingchi.Domain`：实体、元数据目录、统一状态机、权限公式。
- `src/Xingchi.Infrastructure`：DbContext、种子数据、编号服务。
- `src/Xingchi.Api`：Web API + 平台公共能力 + 可直接运行的 Web UI（`wwwroot`）。
- `web/`：Vue 3 + TypeScript + Vite + layui 源码（按边界约束保留；当前环境无 Node.js，未执行构建）。
- `migrations/`：PostgreSQL 迁移脚本（`up/down`，含 DDL + DML 回填）。
- `开发边界约束文件.md`：开发边界与红线。

## 已实现的 Web 功能

- 登录/JWT、角色权限与“创建者可见 + 显式授权”数据权限。
- 元数据驱动的列表与表单渲染：20 个业务实体，字段/控件/字典/操作集中定义。
- 线索→商机→报价→合同→项目 转换下推；统一状态机（提交/送审/审核/驳回/反审核/作废），高危操作二次确认与审计。
- 合同签约主体必填并沿链传递；字典存编码；独立编号服务。
- 开票与收入确认分列；成本四类归集；多对多部分核销与应收余额；项目损益与经营看板。
- 投屏演示路由、后端字段白名单、受控揭示审计。
- 平台公共能力：附件、操作日志、消息、全局搜索、Webhook、定时任务。

## Git（SSH）

```bash
git remote add origin git@github.com:caohailin/test.git
```

本机 `~/.ssh/id_ed25519.pub` 指纹为 `SHA256:Cxs6a5owPoLRdQJ17jPZewaLJ7FFF/uNH37ELEWw5JA`，账号 `383110541@qq.com`，SSH 已验证可认证 GitHub 用户 `caohailin`。

## 说明

- 运行版 UI 使用 Vue 3 全局构建 + layui CDN，由 `wwwroot` 直接提供，无需 Node.js。
- `web/` 为 Vite/TS 源码形态，安装 Node.js 后执行 `npm install && npm run dev` 可独立开发。
- Android 现场端不在本 .NET Web 项目范围内。
