# 发布指南：朋友 / GitHub / Steam

当前版本：**0.4.0**，适配正式版 **build 26775687**。

## 先看结论

| 渠道 | 适不适合 | 做法 |
| --- | --- | --- |
| 发朋友 | ✅ | 直接发 `PerfectVanish-v0.4.0.zip` + 安装说明 |
| GitHub | ✅ 推荐 | 仓库放源码，Release 放 zip |
| Steam 指南（Guide） | ✅ 推荐 | 社区指南放介绍 + GitHub 下载链接 |
| Steam 创意工坊 | ✅ 原生版 | 用原生 ModAPI 移植版，见 [WORKSHOP.md](WORKSHOP.md) |

BepInEx 版和原生工坊版功能一致；工坊只能上传原生版（`src/PerfectVanish.Native`）。

---

## 一、发给朋友

1. 用 `tools/package.ps1` 打包（或直接用 `deliverables/PerfectVanish-v0.4.0.zip`）。
2. 把 zip 和 `docs/INSTALL.md` 一起发过去。
3. 朋友解压到游戏根目录，启动后按 `F6` 开启、**`F10`** 设置。

包里的 `install.bat` 可以双击安装：按提示填游戏目录即可。

---

## 二、GitHub

仓库：https://github.com/Radiance1212/TheWorstClassEver-Kamui

### 1. 提交源码

```powershell
git add .
git commit -m "说明这次改了什么"
git push
```

`.gitignore` 已排除 `deliverables/`、`analysis/`、`bin/`、`obj/` 和游戏开发套件。

### 2. 打 Release

1. 先在本地打包：

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\package.ps1 -Version 0.4.0
```

2. GitHub 仓库页 → **Releases** → **Draft a new release**：
   - Tag：`v0.4.0`
   - Title：`PerfectVanish 0.4.0`
   - 说明：贴 `CHANGELOG.md` 里 0.4.0 的内容
   - 上传：`deliverables/PerfectVanish-v0.4.0.zip` 和 `.sha256`
3. Publish release。

> 上传 Release 附件需要登录 GitHub 网页；命令行没有配置 GitHub CLI / token 时无法自动完成。

### 3. 后续更新

```powershell
git add .
git commit -m "适配 build xxxxx"
git tag v0.4.1
git push
git push --tags
```

然后在 Releases 里再发一版。

### 4. 仓库里不要放什么

- `analysis/`（IL 转储，几十 MB）
- `deliverables/`（zip、截图；用 Release 附件）
- `bin/`、`obj/`

这些已经在 `.gitignore` 里。

---

## 三、Steam 指南（Guide）

1. 打开游戏的社区中心：
   `https://steamcommunity.com/app/5175310/guides/`
2. 右上角 **Create Guide**（创建指南）。
3. 标题：`PerfectVanish 完美虚化 Mod 安装教程`
4. 内容建议：
   - 一句话介绍
   - 前置：正式版 build 26775687
   - 下载：GitHub Release 链接
   - 安装：解压到游戏根目录 → 启动 → `F6` 开启 → `F10` 设置
   - 按键表（`V` 虚化、`R` 火遁、F10 音乐/设置）
   - 已知限制（没装 mod 的人看不到写轮眼/特效，也听不到音乐）
   - 卸载方法
5. 上传 1–2 张截图（`docs/images/sharingan.png` 或游戏内截图）。
6. 语言选 Chinese，发布。
7. 把指南链接贴回 GitHub README。

---

## 四、Steam 创意工坊（原生版）

BepInEx 版不能直接上传工坊，但项目里已经有原生 ModAPI 移植版：

- 源码：`src/PerfectVanish.Native/`（入口 `PerfectVanish.NativeEntry : WorstClassEver.ModAPI.IMod`）
- 成品：`deliverables/workshop/PerfectVanish/`
- 当前已发布条目：`3840244417`
- 上传工具：`sdk/DeveloperKit/WorstClassEver.WorkshopUploader.exe`（需要 Steam 登录，在 GUI 里手动确认）

完整步骤见 [WORKSHOP.md](WORKSHOP.md)。BepInEx 版与工坊版不要同时启用。

---

## 五、发布检查清单

- [ ] `dotnet build` 0 警告 0 错误
- [ ] `VerifyTargets` 输出 `ALL TARGETS OK`
- [ ] 进游戏按 `F6`、`F10`、`V`、`R` 自测（F10 里试播放/停止音乐）
- [ ] `tools/package.ps1` 生成 zip + `.sha256`
- [ ] 解压 zip 到干净目录，确认结构完整
- [ ] README 的 build 号 / 版本号更新
- [ ] GitHub Release 上传 zip + sha256（手动）
- [ ] Steam 指南发布并回链（手动）
- [ ] 工坊原生版用同一个版本号重新上传（需要时，手动）
