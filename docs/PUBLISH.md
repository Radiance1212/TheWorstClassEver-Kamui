# 发布指南：朋友 / GitHub / Steam

## 先看结论

| 渠道 | 适不适合 | 做法 |
| --- | --- | --- |
| 发朋友 | ✅ | 直接发 `PerfectVanish-v0.1.4.zip` + 安装说明 |
| GitHub | ✅ 推荐 | 仓库放源码，Release 放 zip |
| Steam 指南（Guide） | ✅ 推荐 | 社区指南里放介绍 + GitHub 下载链接 |
| Steam 创意工坊 | ❌ 当前不可行 | 游戏只有原生 mod 框架，BepInEx 插件装不进去；需要原生移植 |

---

## 一、发给朋友

1. 用 `tools/package.ps1` 打包（或直接用 `deliverables/PerfectVanish-v0.1.4.zip`）。
2. 把 zip 和 `docs/INSTALL.md` 一起发过去。
3. 朋友解压到游戏根目录，启动后按 `F6` 开启、`F5` 设置。

包里的 `install.bat` 可以双击安装：按提示填游戏目录即可。

---

## 二、GitHub

### 1. 准备

- 安装 [Git](https://git-scm.com/download/win)（或 GitHub Desktop）。
- 注册 GitHub 账号。
- 在 GitHub 网页点 **New repository**：
  - 名字：`PerfectVanish`
  - 可见性：Public（想先私有也行）
  - 不要勾选自动生成 README（本地已有）

### 2. 首次提交

在项目根目录（`hapi1-202611`）打开 PowerShell：

```powershell
git init
git add .
git commit -m "PerfectVanish 0.1.4"
git branch -M main
git remote add origin https://github.com/<你的用户名>/PerfectVanish.git
git push -u origin main
```

> 如果 `git commit` 报“请配置身份”：
> ```powershell
> git config --global user.name "你的名字"
> git config --global user.email "你的邮箱"
> ```

### 3. 打 Release

1. 先在本地打包：

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\package.ps1 -Version 0.1.4
```

2. GitHub 仓库页 → **Releases** → **Draft a new release**：
   - Tag：`v0.1.4`
   - Title：`PerfectVanish 0.1.4`
   - 说明：直接贴 `CHANGELOG.md` 里 0.1.4 的内容
   - 上传：`deliverables/PerfectVanish-v0.1.4.zip` 和 `.sha256`
3. Publish release。

### 4. 后续更新

```powershell
git add .
git commit -m "适配 build xxxxx"
git tag v0.1.4
git push
git push --tags
```

然后在 Releases 里再发一版。

### 5. 仓库里不要放什么

- `analysis/`（IL 转储，几十 MB）
- `deliverables/`（zip、截图；用 Release 附件）
- `bin/`、`obj/`

这些已经在 `.gitignore` 里。

---

## 三、Steam 指南（Guide）

创意工坊不行，但**社区指南**可以放外链，是最接近“在 Steam 上发布”的方式。

1. 打开游戏的社区中心：
   `https://steamcommunity.com/app/5175310/guides/`
2. 右上角 **Create Guide**（创建指南）。
3. 标题：`PerfectVanish 完美虚化 Mod 安装教程`
4. 内容建议：
   - 一句话介绍
   - 前置：正式版 build 26557137
   - 下载：GitHub Release 链接
   - 安装：解压到游戏根目录 → 启动 → `F6` 开启 → `F5` 设置
   - 按键表
   - 已知限制（没装 mod 的人只看到文字）
   - 卸载方法
5. 上传 1–2 张截图（`docs/images/sharingan.png` 或游戏内截图）。
6. 语言选 Chinese，发布。
7. 把指南链接贴回 GitHub README。

---

## 四、Steam 创意工坊（为什么不行）

本作确实有原生 mod 框架：`WorstClassEver.Modding`

- `ModManifest`：`id / name / version / apiVersion / assembly / entryType / dependencies`
- `ModRuntime`：加载 `IMod` 程序集、JSON 覆盖、依赖
- `ModWorkshopClient`：检查 AppID 5175310、订阅/下载/安装 Workshop 内容

但：

1. **游戏只实现了 Workshop 的“订阅/下载”**，没有上传/发布入口（没有 `CreateItem` / `SubmitItemUpdate` 的工坊上传流程）。
2. **Workshop 内容会装到** `steamapps/workshop/content/5175310/<id>/`，而 BepInEx 必须写进游戏根目录（`winhttp.dll`、`doorstop_config.ini`、`BepInEx/`）——Workshop 包做不到。
3. 原生 mod 只加载 `manifest.json` + `IMod` 程序集，**不会加载 BepInEx 插件**。

所以：**这个 BepInEx 版本不能直接上创意工坊。**

如果以后一定要上工坊，需要另做一个**原生 ModAPI 移植版**：

- 用 `WorstClassEver.ModAPI.IMod` 重写入口；
- 打包 `manifest.json` + `Assembly`；
- 用 Steamworks `ISteamUGC`（或 SteamCMD `workshop_build_item`，AppID 5175310）上传；
- 但原生框架能不能做 Harmony 补丁、能不能覆盖 UI，需要单独验证，工作量不小。

现阶段建议：**GitHub Release + Steam 指南**。

---

## 五、发布检查清单

- [ ] `dotnet build` 0 警告 0 错误
- [ ] `VerifyTargets` 输出 `ALL TARGETS OK`
- [ ] 进游戏按 `F6`、`F5`、`F11` 自测
- [ ] `tools/package.ps1` 生成 zip + `.sha256`
- [ ] 解压 zip 到干净目录，确认结构完整
- [ ] README 的 build 号 / 版本号更新
- [ ] GitHub Release 上传 zip + sha256
- [ ] Steam 指南发布并回链
- [ ] 在 README 里写清楚“没装 mod 的人只能看到文字”
