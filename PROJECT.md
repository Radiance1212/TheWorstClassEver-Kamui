# PerfectVanish — 项目说明

《我带过的最差一届》正式版（Steam App ID 5175310，build 26775687，Unity 2022.3.62f3 / Mono）的 BepInEx 5 插件。
粉笔/控制命中玩家的瞬间触发「完美虚化」：取消这次命中、短时间内无敌 + 加速，并带时缓 / 压暗 / 紫光表现；
装了 mod 的其他玩家会在其身上看到写轮眼，完美播报由房主用游戏原生横幅发给所有人。
0.4.0 还包含原生工坊移植版、火遁和 8 段可选音乐。

游戏安装在：`D:\steam\steamapps\common\Worst Class Ever`

## 目录结构

```
src\PerfectVanish\        插件源码（.NET Framework 4.7.2，net472）
  Plugin.cs               BepInEx 入口、Harmony PatchAll
  Driver.cs               自愈式驱动器：挂在 UpdateManager.Update 上，负责按键与重建 UI
  Vanish.cs               状态机：完美窗口、无敌、冷却、目标判定、广播
  VanishVisuals.cs        时缓 / 压暗 / 紫光，含 Time.timeScale 看门狗
  EyeEffect.cs            他人视角的写轮眼：图集动画 + 音效 + FX 同步接收
  Fireball.cs             火遁：Unity 球体/爆炸粒子、房主命中校验、老师眩晕同步
  MusicPlayer.cs          8 段音乐：本地播放、最后存活者广播、WAV 解析
  SettingsPanel.cs        F10 设置页（数值 / 改键 / 火遁 / 音乐）
  Patches.cs              Harmony 补丁（眩晕、抓取、墨水瓶、移速、FX、UpdateManager）
  ModConfig.cs            全部可调项
  Hud.cs / InputWatcher.cs
tools\IlDump\             反编译辅助：导出类型/方法/IL
tools\VerifyTargets\      游戏更新后校验所有补丁目标是否还存在
src\PerfectVanish.Native\ 原生 ModAPI / 创意工坊移植版（IMod 入口）
analysis\                 反编译产物（wce-index.txt + 各方法的 IL）
dist\PerfectVanish\       可分发目录（BepInEx + 插件 + 图集/音效）
deliverables\             打包好的 zip 与实机截图
```

## 构建

```powershell
$env:DOTNET_CLI_HOME="$env:TEMP\dsh-dotnet"; $env:NUGET_PACKAGES="$env:TEMP\dsh-nuget"
dotnet build .\src\PerfectVanish\PerfectVanish.csproj -c Release
```

离线可用：csproj 直接引用正式版 `Managed` 目录里的 Unity/Mirror/Assembly-CSharp，以及
`dist\PerfectVanish\BepInEx\core` 里的 BepInEx 与 0Harmony。
不需要联网还原 NuGet（net472 引用本机 Targeting Pack）。

## 安装 / 同步到游戏

```powershell
Copy-Item .\src\PerfectVanish\bin\Release\PerfectVanish.dll "D:\steam\steamapps\common\Worst Class Ever\BepInEx\plugins\PerfectVanish\" -Force
```

或者把 `dist\PerfectVanish\*` 覆盖到游戏根目录（含 winhttp.dll、doorstop_config.ini、BepInEx）。

首次运行默认**关闭**（`[General] Enabled = false`）：没有 HUD、不播特效、不拦截、不广播；
进游戏按 `F6` 开启，状态会写回 cfg。

配置文件：`D:\steam\steamapps\common\Worst Class Ever\BepInEx\config\com.deepseek.perfectvanish.cfg`
日志：同目录 `BepInEx\LogOutput.log`。

## 按键

| 键 | 功能 |
| --- | --- |
| `F6` | 开/关整个 mod（默认关闭；关掉后 HUD / 特效 / 拦截 / 广播全停，状态写回 cfg） |
| `V` | 虚化（Key / KeyCooldown 模式） |
| `F7` | 局内切换 Auto → Key → KeyCooldown |
| `F8` | 完整虚化预览（本地全表现 + 给其他人同步写轮眼和通知），手动触发**绕过限流** |
| `F9` | HUD 开关 |
| `F10` | 设置页（CD、按键、火遁、音乐等）；旧配置里的 F5 自动迁移 |
| `R` | 火遁（所有装了 mod 的玩家可用，房主校验命中） |

旧的 `F10` 联机自检与 `F11` 写轮眼预览已移除。

## 原理要点

- 命中判定在**扔粉笔的人**客户端，`ChalkHitRequest_C2S` 上报房主，房主校验距离 ≤3m 后执行
  `StudentStunComponent.GetStun(true)` 并广播。
- 插件在 `GetStun` 前缀拦截（房主侧），直接返回 false → 不进入眩晕、不广播。
- 客户端侧另拦 `OnResponseStunState`，但那只影响本机表现（房主权威，见「已知限制」）。
- 抓取拦截在 `CatchComponent.CatchUnit`；墨水瓶拦 `InkScreenComponent.ApplyInk`；加速在
  `InputComponent.GetCurrentMoveSpeed` 后置乘算。
- 对外可见性：
  - 写轮眼走 `FxManager.SpawnFxSync(990001, ...)` → `UnitMessageHandler.OnSpawnFxSyncRequest`
    → `BroadcastToAll(SpawnFxSyncResponse_S2C)`；客户端 `OnSpawnFxSyncResponse` 先做
    `CreaterUID == localPlayerUID` 去重（所以触发者自己看不到），再调 `FxManager.SpawnFx`。
    插件在 `SpawnFx` 前缀里识别 990001，按 `CreaterUID` 找到单位并生成世界空间广告牌；
    没装 mod 的客户端走到原版 `SpawnFx`，找不到 cfg 只记一条日志，不显示东西。
  - 通知走 `ElevatorTip_S2C { text }` → `GameNotifyManager.ShowCommonNotify(text, null, 3f)`，
    本地化查不到时原样显示，`icon = null` 有判空保护。
- `Time.timeScale` 是进程级全局状态：用静态持有序 + `OnDestroy` + 每帧看门狗三重释放，
  防止场景切换把游戏永久卡在慢放。
- 总开关在 `Driver.Tick` 的最前面处理：`F6` 翻转 `Enabled` 并写盘；关闭时 `Vanish.Clear()` +
  `EyeEffect.ClearAll()` 立刻收掉表现，之后整帧直接 return，所有按键/补丁路径都不会再触发。

## 已知限制

- 非房主客户端无法真正免疫：房主那边仍判定命中；要真免疫需要房主也装（`Scope = Whitelist` + SteamID）。
- 写轮眼只对装了 mod 的客户端可见；没装的客户端只有文字通知，屏幕上不会出现图案。
- 正式版更新后方法签名可能变化，先跑 `dotnet run --project tools\VerifyTargets` 校验。

## 版本差异备忘

10.30 版与 11.2 版的差异（用户已确认保留 11.2 这版）：

| 项 | 10.30 | 11.2（当前） |
| --- | --- | --- |
| 通知 `Announce` | 开 | 开（曾一度默认关，已恢复） |
| 广播限流 | 无 | `CueCooldown = 2`，手动键绕过 |
| 时缓 | 0.35× / 0.55s | 0.5× / 0.35s |
| 压暗 | 0.45 | 0.25 |
| 视频 | 全屏 | 70% 居中（`[Video] Scale`，11.4 已删除） |
| 紫光 | 3.0 / 4.5 | 1.8 / 3.2（写死在 VanishVisuals） |

想回到 10.30 的观感，改配置 `SlowScale/SlowDuration/DarkenAlpha` 即可；
紫光强度需要改 `VanishVisuals.cs` 后重新编译。

## 11.3 调整

- **删除身体扭曲**（`Wobble` / `WobbleAmplitude`）：它实际表现为整个画面跟着晃，不符合原始要求。
  现在只剩时缓、压暗、紫光，不再改角色渲染根的缩放/旋转。
- **删除同步烟雾**（`SyncCue` / `SyncCueEffectId` / `SyncCueOnPreview` / `FxManager.SpawnFxSync`）：
  别人屏幕上不再出现烟雾弹，只保留 `ElevatorTip_S2C` 文字通知。
- 顺带删掉只为验证烟雾存在的 `Debug.ClientFxAfter` / `TestClientVisibleFx`。

## 11.4 调整

- **删除全屏视频**：`VideoOverlay.cs` 和整个 `[Video]` 配置移除，`vanish.mp4` 不再随包分发；
  触发时不再播全屏画面。
- **写轮眼改为只出现在别人视角**：`SpawnFxSync(990001)` → 客户端 `FxManager.SpawnFx` 前缀拦截，
  32 帧图集（源片 1.13–2.17s 第一次出现的片段）贴在触发者身上，直径 `EyeScale = 1.25 × 模型`。
- 触发、动画、音效同帧开始：音效取源片 1.13–2.60s 那段（`sharingan.wav`），
  客户端在收到 FX 时本地播放；房主在触发时播放。
- 触发者本人看不到：走游戏自带的 `CreaterUID == localPlayerUID` 去重。
- 图集与音效随包分发：`sharingan_atlas.png` / `sharingan.wav`。

## 11.5 正式版移植（build 26545780 → 26775687）

正式版把网络/实体 ID 从 `uint` 换成 `ulong`，并改了几个补丁目标：

| 目标 | 试玩版（旧） | 正式版（当前） |
| --- | --- | --- |
| 实体/玩家 UID | `uint` | `ulong`（`LogicObject.UID`、`UnitManager.localPlayerUID`） |
| 眩晕入口 | `GetStun(bool fromChalk)` | `GetStun(EStunType, float)`（build 26775687 起多了横向斩击减伤参数） |
| 眩晕响应 | `OnResponseStunState(bool, bool)` | `OnResponseStunState(bool, EStunType)` |
| 墨水瓶 | `ApplyInk(float, string)` | `ApplyInk(float, string, float?)` |
| 找单位 | `GetUnitByUID(uint)` | `GetUnitByUID(ulong)` |
| FX 同步 | `SpawnFx / SpawnFxSync(... uint ownerUID ...)` | `... ulong ownerUID ...` |
| 粉笔路径 | 房主 `OnChalkHitRequest` → 目标 `GetStun` | 相同（`EStunType.Chalk` = 0） |

`tools\VerifyTargets` 已按正式版更新；`csproj` 的 `GameManaged` 指向正式版 `Managed`，
`BepCore` 改用 `dist\PerfectVanish\BepInEx\core`（旧 wallpaper_engine 路径已不存在）。

## 11.6 控制 / 速度 / 表现

- **加速 1.5×**：`InputComponent.GetCurrentMoveSpeed()` 后置乘算，叠在正式版的移速设置 / 跑动 /
  加速药水之上。
- **控制全覆盖**：`GetStun` / `OnResponseStunState` 现在接受所有 `EStunType`；新增
  `StudentStunComponent.ApplyStun`（私有）、`BeCatchedComponent.OnGetCatched`、
  `UnitMessageHandler.OnChalkHitRequest`、`SkillMessageHandler.OnTeacherBindStudentMessageResponse`
  四个补丁。粉笔、香蕉、剑、老师斩击、电击、抓捕、捆绑/押送、女老师绑人技能都会触发。
- **写轮眼位置/朝向**：竖直放在触发者背后（背饰），并对每个客户端朝向其本地镜头（billboard），
  从任意观察角度都是正对的眼睛；不再按伤害来源定向。
- `SpawnFxSync` 的 `BornRotation` 仍保留在协议里，但眼睛不再使用它。
  粉笔 / 抓捕 / 捆绑能拿到真实来源；香蕉/剑/电击走眩晕接口，拿不到攻击者，退回人物朝向。
- **表现增强**：时缓 `0.35× / 0.6s`，压暗 `0.5`（本地屏幕叠加，触发者自己可见）。

## 11.7 设置页面 / 普通·完美拆分

- 新增 `SettingsPanel.cs`：UGUI 面板（现在是 F10 开关，旧配置 F5 自动迁移），参照游戏设置页的暗色面板 + 左标签右控件布局。
  可调：开关、虚化 CD、触发按键（改绑）、判定窗口、普通时长/倍率、完美时长/倍率、
  单局完美次数（0=无限）、释放台词、触发台词。改动即时写回 cfg。
- 普通/完美拆分：`PressKey` 只进入普通相位（`NormalDuration` / `NormalSpeedMultiplier`）；
  `TryNegateHit` 只有在按下后的 `PerfectWindow` 内被控才升级为完美
  （`PerfectDuration` / `PerfectSpeedMultiplier`），并消耗一次单局次数。
- `PerfectUsesPerRound`（0=无限）在场景或本地单位变化时重置（`Vanish.TickRound`）。
- 广播拆成 `AnnounceNormal/FormatNormal` 与 `AnnouncePerfect/FormatPerfect`，各有独立节流。
- 设置页打开时把本地移速置 0，避免边调边跑；关闭恢复。
- `[Debug] MenuOnStart` 可在启动时自动打开设置页，仅用于 UI 调试。

## 11.8 被控保护 / 作用范围

- `Vanish.IsControlled(Unit)`：检查 `Unit.IsStun`、`StudentStunComponent.isStuned/isRecovery`、
  `BeCatchedComponent.catcher / CapturingTeacherUID`。已经处于控制状态时：
  - `PressKey` 直接忽略（不会进入普通/完美），
  - `TryNegateHit` 返回 false，让老师的挂人/捆绑流程正常走完，避免卡住。
- 设置页新增「可虚化玩家」：循环 `Scope` = 仅自己 / 白名单 SteamID / 房间内所有玩家，
  用来控制房间里的任意玩家是否可触发虚化。

## 11.9 客户端触发广播 / 作用范围

- `Scope` 默认改回 `LocalPlayer`：**只有装了 mod 的玩家自己触发**；UI 的「可虚化玩家」只在
  仅自己 / 白名单之间循环。
- 非房主触发也能广播：`BroadcastEye` 不再限制 host，`SpawnFxSync` 的客户端路径把请求发给服务器；
  房主在 `OnSpawnFxSyncRequest` 后置补丁里用 `ElevatorTip` 中继一条完美台词。
  结果是：装 mod 的客户端看到写轮眼，没装 mod 的客户端看到文字。
- `AnyStudent` 的“房主全保护”代码保留为手动配置选项（UI 不再循环到它），默认关闭。
- 游戏更新到 **build 26775687**：`GetStun` / `OnResponseStunState` 新增
  `horizontalSlashStunReduction` 参数，`VerifyTargets` 已同步。

## 11.10 观察者表现

- FX 接收端在生成写轮眼之后调用 `Driver.PlayVisuals(trigger, PerfectDuration)`：
  每个装了 mod 的观察者都会给触发者挂紫光，并在**自己本地**触发时缓 / 压暗。
- 没装 mod 的客户端无法收到自定义写轮眼或时缓：游戏没有可复用的全局 `Time.timeScale`
  消息或紫色光效通道；播报也已改为本机显示，因此未装客户端没有文字。

## 11.12 房主权威 / 播报拆分 / 老师适配（build 26775687）

- 客户端虚化时把 `NormalId` / `PerfectId` FX 请求发给房主；房主按 UID 记保护窗口，
  在 `GetStun`、`ApplyStun`、`OnChalkHitRequest`、`OnInkHit`、`OnTaserImpact`、绑定/抓捕入口吞掉控制，
  不再广播“倒地”状态，解决“别人看你倒地、你自己能走”。
- 客户端只有在收到房主配置后才隐藏本地眩晕（`CanHideLocalStun`），房主没装 mod 时不单方面隐藏，避免分叉。
- 普通播报只在本地 `Hud.Toast`；完美播报由每个装了 mod 的客户端在收到 FX 后用**自己的** `AnnounceFormatPerfect` 本地显示。
  （0.2.3 起完美播报改为触发者文案经房主原生横幅广播给所有人，详见 CHANGELOG。）
- 房主每 10 秒用私有 FX id `990010/990011/990012` 下发 CD、普通/完美时长与倍率、窗口、次数、时缓参数；
  成员设置页滑条 `interactable=false`。
- 老师：`IsTarget` 允许 `IsTeacher`；新增 `TeacherStunComponent.GetStun/GetSlip/ApplyStun` 与
  `UnitMessageHandler.OnInkHit` / `OnTaserImpact` 的房主端拦截。

## 11.11 普通/完美双特效与音效

- 新素材 `perfect_alt.wav`（7.45–8.45s，峰归一 0.72）与 `normal.wav`（8.25–9.55s 低频段，峰 0.55）。
- 普通虚化：图集第 3 帧固定小眼睛（`NormalId = 990002`），持续 `NormalDuration`，本地 + 观察者
  都显示并播放 `normal.wav`。
- 完美虚化：大眼放大动画（`PerfectIdA = 990001` / `PerfectIdB = 990003`），音效在 `sharingan.wav`
  与 `perfect_alt.wav` 之间随机；观察者按 FX id 播放对应音效，并挂紫光/本地时缓。
- 普通被完美升级时 `StopNormal` 收掉小眼睛，改播大眼动画。

## 交接 / 验收

```powershell
# 1. 构建：应 0 警告 0 错误，且产物可复现（同一 SHA256）
dotnet build .\src\PerfectVanish\PerfectVanish.csproj -c Release
# 2. 校验所有 Harmony 目标仍存在（游戏更新后先跑这个）
dotnet run --project .\tools\VerifyTargets -c Release    # 期望 ALL TARGETS OK
# 3. src\bin\Release、dist、deliverables 压缩包里的 PerfectVanish.dll 应为同一哈希
```

- 交付物：`deliverables\PerfectVanish-v0.1.0.zip` —— 运行时包，含 BepInEx 5 + 插件 + 写轮眼图集/音效 + README + install.ps1。
- `dist\PerfectVanish` 是同一版本的未压缩目录；游戏内已装 DLL 也与此一致。
- 未完成项：`deliverables` 里两张截图还是 10.30 观感（全屏视频 / 45% 压暗 / 烟雾），
  后续删了视频、扭曲和烟雾也没有重截；写轮眼的新位置/大小需要实机截图确认。
