# 创意工坊（原生版）发布

BepInEx 版不能上工坊；这个目录是**原生 ModAPI 版**：

- 入口：`PerfectVanish.NativeEntry : WorstClassEver.ModAPI.IMod`
- 依赖：包内自带 `0Harmony.dll` / MonoMod，运行时从 Mod 目录加载
- 素材：`PerfectVanish\sharingan_atlas.png` 等
- 配置：写到 `ModContext.ConfigDirectory`

成品文件夹：`deliverables\workshop\PerfectVanish\`

```
PerfectVanish\
├─ mod.json
├─ PerfectVanishNative.dll
├─ 0Harmony.dll
├─ MonoMod.Utils.dll
├─ MonoMod.RuntimeDetour.dll
└─ PerfectVanish\
   ├─ sharingan_atlas.png
   ├─ sharingan.wav
   ├─ perfect_alt.wav
   └─ normal.wav
```

## 本地实测结果（2026-11-15）

原生包已在本机实机跑通：

```
[Mods] Loaded perfectvanish 0.1.2
[Mod:perfectvanish] [Info] [Vanish] native Harmony patches applied (18 ok, 0 failed)
[Mod:perfectvanish] [Info] [Vanish] native loaded  scope=LocalPlayer mode=Auto
[Mod:perfectvanish] [Info] [Vanish] mod ON
```

说明 `mod.json`、DLL 入口、`0Harmony` 加载、`IMod.OnLoad`、F6 热键都正常。
测试时用 `Mods/load-order.json` 的 `version: 2` 结构启用；正式上传由上传器管理，不需要手写。

1. 暂时禁用 BepInEx 版（把 `BepInEx\plugins\PerfectVanish` 改名），避免两套补丁同时生效。
2. 把 `deliverables\workshop\PerfectVanish` 整个复制到 `Worst Class Ever\Mods\PerfectVanish`。
3. 启动游戏 → 模组面板里勾选并保存 → 重启。
4. 进房间按 `F6` 开启，`F5` 设置，`V` 试普通/完美。
5. 看模组面板的加载状态和报错；日志里应有 `[Vanish] native loaded` 和 `native Harmony patches applied`。

如果加载失败，把模组面板的完整报错发我。

## 上传

1. 启动 Steam，登录拥有游戏的账号。
2. 运行 `sdk\DeveloperKit\WorstClassEver.WorkshopUploader.exe`。
3. 连接 Steam → 选择文件夹 `deliverables\workshop\PerfectVanish`。
4. 填写工坊标题/说明（Mod 基本信息仍在 `mod.json`）。
5. 依赖/冲突：本版留空；网络类勾选（会同步 FX/配置，属于联机同步规则）。
6. 点击 **检查包**，按提示修到“包结构检查通过”。
7. 先选 **私密** 可见性，点击 **创建并上传**；确认账号、标题、可见性。
8. 用“在 Steam 查看此 Mod”检查页面；订阅测试没问题后改为公开，再 **更新并上传**。
9. 保留工具生成的 `PerfectVanish.workshop.json`，下次更新用同一个文件夹。

## 注意

- `mod.json` 的 `apiVersion` 必须是 `1`（游戏只接受 1）。
- `entryType` 必须是 `PerfectVanish.NativeEntry`，`assembly` 必须是 `PerfectVanishNative.dll`。
- 原生版还没在游戏里实机跑过；先本地测，再上传。
- 上传必须由你的 Steam 账号在 GUI 里确认，我无法代点。
