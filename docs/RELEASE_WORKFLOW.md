# MotiWall 版本发布与增量打包规范

每次发布新版本时严格遵循以下规范：

## 1. 增量包打包基准（防止跨版本漏文件）
- 使用 `scripts/build-patch.ps1` 生成小版本增量包（`v1.0.x`）时，**始终以同一大版本初始包（如 `v1.0.0`）作为 `-BaselineDir` 基准**（或不传 `-BaselineDir` 打核心 + UI + WebView2 全量补丁），禁止仅对比上一个相邻小版本生成 diff。
- 这样无论用户中间跳过多少个小版本，都能通过最新增量包一步完整升级。

## 2. 压缩包结构与版本选择说明
- 完整版（`MotiWall-vX.Y.Z-win-x64.zip`）与精简版（`MotiWall-vX.Y.Z-win-x64-lite.zip`）压缩包内**必须嵌套 `MotiWall\` 一级目录**。
- Release 页面与官网需使用**中英文双语**说明，并明确标注：**未安装 .NET 9 的电脑、新装机系统或受管控办公电脑建议下载零依赖绿色版**。

## 3. 国内 CDN 增量清单与 R2 直链分发
- **完整包与精简包**：通过 `wrangler r2 object put motiwall-downloads/<file> --file <path> --content-type "application/zip" --remote` 上传至 Cloudflare R2（直链域名 `https://dl.motiwalls.com/`）。
- **增量清单（`docs/motiwalls-site/updates/version.json`）**：每次发版同步更新 `version.json` 与 `MotiWall-update-vX.Y.Z.zip`（确保增量包 `< 25 MB` 以适配 Cloudflare Pages）。
- 清单必须包含：`version`（3 段简短格式如 `"1.0.3"`）、`minPatchVersion`、`fileName`、`url`、`fullFileName`、`fullUrl`（指向 `https://dl.motiwalls.com/...`）、`changelog`。
- 当跨大版本不兼容增量补丁时，提高 `minPatchVersion`；旧版本客户端会自动切换为 `fullUrl` 完整包升级。
