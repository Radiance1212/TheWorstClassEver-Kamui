# 创意工坊（原生版）发布

BepInEx 版不能上工坊；这个目录是**原生 ModAPI 版**：

- 入口：`PerfectVanish.NativeEntry : WorstClassEver.ModAPI.IMod`
- 依赖：游戏本体自带 `0Harmony.dll`（宿主程序集），包内**不能**再放一份；DLL 只引用它
- 素材：`PerfectVanish\sharingan_atlas.png` 等
- 配置：写到 `ModContext.ConfigDirectory`

成品文件夹：`deliverables\workshop\PerfectVanish\`

```
PerfectVanish\
├─ mod.json
├─ PerfectVanishNative.dll
└─ PerfectVanish\
   ├─ sharingan_atlas.png
   ├─ sharingan.wav
   ├─ perfect_alt.wav
   ├─ normal.wav
   ├─ fireball_explosion.wav
   ├─ music_*.wav（8 段）
   └─ music_map.txt
```

## 本地实测结果（2026-12-08）

原生包已在本机实机跑通：

```
[Mods] Loaded perfectvanish 0.4.0
[Mod:perfectvanish] [Info] [Vanish] native Harmony patches applied (18 ok, 0 failed)
[Mod:perfectvanish] [Info] [Vanish] native loaded  scope=LocalPlayer mode=Auto
[Mod:perfectvanish] [Info] [Vanish] mod ON
```

说明 `mod.json`、DLL 入口、宿主 `0Harmony`、`IMod.OnLoad`、F6 热键都正常。
测试时用 `Mods/load-order.json` 的 `version: 2` 结构启用；正式上传由上传器管理，不需要手写。

1. 暂时禁用 BepInEx 版（把 `BepInEx\plugins\PerfectVanish` 改名），避免两套补丁同时生效。
2. 把 `deliverables\workshop\PerfectVanish` 整个复制到 `Worst Class Ever\Mods\PerfectVanish`。
3. 启动游戏 → 模组面板里勾选并保存 → 重启。
4. 进房间按 `F6` 开启，**`F10`** 设置；`V` 试普通/完美，`R` 火遁，F10 里可选曲播放/停止。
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
- 上传必须由你的 Steam 账号在 GUI 里确认，我无法代点。

## 当前发布状态

- 已发布条目：`3840244417`（`deliverables\workshop\PerfectVanish.workshop.json` 里记录的 PublishedFileId）。
- 本机 Steam 订阅目录 `steamapps\workshop\content\5175310\3840244417` 已包含 0.4.0 的原生 DLL 与全部 8 段音乐。
- 本地 `Mods\PerfectVanish` 已从旧的 0.1.8 更新为 0.4.0（与 `deliverables\workshop\PerfectVanish` 一致）。
- 如果还要更新工坊文字/封面/版本，需要按上面的步骤启动上传器手动确认。
