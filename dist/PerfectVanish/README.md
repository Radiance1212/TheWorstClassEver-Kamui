# 完美虚化 / Perfect Vanish

《我带过的最差一届》正式版（Steam App ID 5175310）BepInEx 插件：粉笔命中的瞬间触发「完美虚化」——取消这次攻击、3 秒无敌、1.3 倍加速，并附带**时缓 + 变暗 + 紫光**；其他玩家还会看到一圈写轮眼出现在触发者身上。

你是房主时，**装了 mod 的其他玩家会看到你身上的写轮眼**，所有人还会收到一条虚化通知；不会再往别人屏幕上盖烟雾。

> 这一版默认是**关闭**的（还没做完，不想直接展示）。进游戏按 `F6` 开启，详见下面的「开关」。

## 效果

| 项目 | 默认值 | 说明 |
| --- | --- | --- |
| 完美虚化 | 3 秒 / ×1.5 | 在完美窗口内被控制时触发：本次控制无效，期间免疫粉笔/香蕉/剑/斩击/电击等眩晕、墨水瓶、抓捕与捆绑；消耗一次单局次数。写轮眼**突然放大** + 紫光 + 时缓，音效在原版/新素材之间随机 |
| 普通虚化 | 1.5 秒 / ×1.2 | 按下触发键立刻进入的较短相位：**小眼睛脉动 + 低频音效**；窗口外再被控制也不会升级 |
| 完美窗口 | 0.3 秒 | 按下后这么久内被控制才算完美 |
| 单局完美次数 | 0（无限） | 每次换场景 / 换角色重置 |
| 冷却 | 8 秒 | 仅 KeyCooldown 模式（Auto 可选开启） |
| 时缓 | 0.35× / 0.6 秒 | 触发瞬间全局慢放，随后 0.3 秒缓回 |
| 变暗 | 50% | 本地屏幕压暗，触发者自己也能看到 |
| 紫光 | 点光源 1.8 / 3.2 | 贴在虚化角色身上，脉冲闪烁（强度/范围写死） |
| 写轮眼 | 他人可见 | 完美大眼竖直贴在触发者**身后**，始终朝向本地镜头（每个玩家都正对看到）。直径约 1.25× 模型，约 1 秒；**完美大眼自己看不到，普通小眼睛自己能看到** |
| 控制触发 | 全部 | 粉笔、香蕉、剑、老师近战/斩击、抓捕、捆绑、电击等控制都会触发虚化 |
| 同步通知 | 本地 | 普通只显示给自己；完美由每个装了 mod 的客户端用自己的格式本地显示；不再全房间广播 |

## 安装

先关闭游戏，然后把压缩包里的内容整体复制到游戏根目录（和 `Worst Class Ever.exe` 同级）：

```
Worst Class Ever\
├─ winhttp.dll
├─ doorstop_config.ini
├─ .doorstop_version
├─ install.bat / install.ps1
└─ BepInEx\
   ├─ core\...
   └─ plugins\PerfectVanish\
      ├─ PerfectVanish.dll
      ├─ sharingan_atlas.png
      ├─ sharingan.wav
      ├─ perfect_alt.wav
      └─ normal.wav
```

也可以双击 `install.bat`，按提示填游戏目录。或者：

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1 -GameDir "D:\steam\steamapps\common\Worst Class Ever"
```

启动游戏后按 **`F6`** 开启（默认关闭），按 **`F5`** 打开设置。首次运行会生成 `BepInEx\config\com.deepseek.perfectvanish.cfg`。

## 按键

| 键 | 作用 |
| --- | --- |
| `F5` | 打开/关闭模组设置页面 |
| `F6` | 开/关整个 mod（默认关闭；关掉后 HUD、特效、拦截、广播全部停用） |
| `V` | 虚化（Key / KeyCooldown 模式） |
| `F7` | 局内循环切模式：Auto → Key → KeyCooldown |
| `F8` | 预览一次完美虚化（其他人会看到写轮眼 + 通知） |
| `F9` | 显示/隐藏 HUD |
| `F10` | 联机自检：只发通知，不触发虚化 |
| `R` | 火遁原型：红色球体 + 烟雾 + 老师眩晕（房主） |

## 设置页面（F5）

局内按 `F5` 打开，鼠标操作，`Esc` 或「关闭」退出；打开时角色会停住，避免边调边跑。所有改动即时写入 `BepInEx\config\com.deepseek.perfectvanish.cfg`。

页面里可以调：

- 开启模组
- 虚化 CD
- 触发按键（点一下再按任意键改绑）
- 判定窗口
- 普通虚化时长 / 普通加速倍率
- 完美虚化时长 / 完美加速倍率
- 单局完美次数（0 = 无限）
- 可虚化玩家：仅自己 / 白名单 SteamID（点按钮循环）
- 释放台词、触发台词（`{0}` = 玩家名，留空则不广播）

## 开关（默认关闭）

这版还没做完，所以**首次装好是关闭状态**：没有 HUD，不播时缓/压暗，也不发写轮眼或通知。

- 局内按 `F6` 开/关；开关状态会写回 cfg 的 `Enabled`，下次启动沿用。
- 关闭的瞬间会收掉压暗和写轮眼、结束时缓并把 `Time.timeScale` 还原，不会卡在慢放。
- 也可以直接改配置：`Enabled = true` 就是开机即开。

## 三种模式

- **Auto**：每次被控都直接完美（消耗单局次数）。
- **Key**：按 `V` 先进入普通虚化；按下的 0.3 秒内被控才升级为完美。
- **KeyCooldown**：同 Key，但按下后进入冷却（默认 8 秒）。

## 联机

游戏是**房主权威**：粉笔命中由扔粉笔的人在本地判定，上报房主，房主执行眩晕并广播。

- **只有装了 mod 的玩家能触发**：默认作用范围 `LocalPlayer`，每个玩家在自己客户端上判断和触发。
- **房主同步拦截**：客户端按下 `V` 时会把普通/完美的 FX 请求发给房主，房主据此在服务端吞掉眩晕/抓捕/捆绑/墨水瓶/电击，其他客户端不会再看到你倒地。
- **数值以房主为准**：CD、普通/完美时长与倍率、判定窗口、次数、时缓参数由房主每 10 秒下发；成员设置页的数值滑条锁定，改了也会被覆盖。
- **装了 mod 的其他人**：会看到写轮眼 + 触发者身上的紫光，并且**自己本地也会时缓/压暗**（观察者表现）。
- **没装 mod 的人**：看不到写轮眼/紫光，也不会被时缓；普通播报只有触发者自己可见，完美播报由每个装了 mod 的客户端用自己的格式本地显示，未装的人没有播报。
- **房主没装 mod 时**：客户端不会单方面隐藏眩晕（否则会和房主端分叉），此时虚化只有本地视觉，不保证免疫。

通知已不再全房间广播：普通 `AnnounceFormatNormal` 只显示在自己屏幕；完美 `AnnounceFormatPerfect` 由每个装了 mod 的客户端在收到 FX 后用自己的格式本地显示。`{0}` 是触发者名字，留空则不显示。

**联机自检**：进房间后按 `F10` 只发一条测试通知（不需要真的被打），用来确认 `ElevatorTip` 通道仍然正常。

**联机自检**：进房间后按 `F10` 只发一条通知（不需要真的被打），日志里应出现：

```
[Vanish] test broadcast: host=True players=N
[Vanish] announcement sent: XXX 完美虚化！
```

想看写轮眼就按 `F8`：自己屏幕上只会走一遍本地表现，**写轮眼在别人屏幕上**；让朋友确认一下位置和大小。

## 配置

```ini
[General]
Enabled = false
Scope = LocalPlayer
SteamIds =
ActivateKey = V
ModeKey = F7
PreviewKey = F8
HudKey = F9
ToggleKey = F6
MenuKey = F5

[Timing]
Mode = Auto
PerfectDuration = 3
NormalDuration = 1.5
PerfectWindow = 0.3
Cooldown = 8
AutoCooldownEnabled = false

[Effects]
NormalSpeedMultiplier = 1.2
PerfectSpeedMultiplier = 1.5
PerfectUsesPerRound = 0
BlockCatch = true
BlockInk = true

[Multiplayer]
AnnounceNormal = true
AnnounceFormatNormal = {0} 虚化
AnnouncePerfect = true
AnnounceFormatPerfect = {0} 完美虚化！
CueCooldown = 2

[Visual]
VisualsEnabled = true
SlowMotion = true
SlowScale = 0.35
SlowDuration = 0.6
DarkenAlpha = 0.5
Glow = true
GlowColor = #B85CFF
EyeEffect = true
EyeScale = 1.25
EyeOpacity = 1
EyeSound = true
EyeVolume = 0.8

[UI]
ShowHud = true

[Debug]
AutoPreviewAfter = 0
Screenshot = false
EyePreviewKey = F11
MenuOnStart = false
```

上面是插件首次运行写出的全部默认值，完整列表以 `BepInEx\config\com.deepseek.perfectvanish.cfg` 为准。

> 装过旧版的注意：旧 cfg 里的 `[Video]` 段、`SpeedMultiplier`、`Announce` / `AnnounceFormat` 都已经没用了，可以删掉；新的普通/完美参数在 `[Effects]` / `[Multiplayer]` 下。已有的 cfg 不会自动套用新默认值，想恢复出厂就把 cfg 删掉重启。

说明：

- **加速**：普通 `NormalSpeedMultiplier`（1.2）、完美 `PerfectSpeedMultiplier`（1.5），都乘在 `InputComponent.GetCurrentMoveSpeed()` 的最终结果上，叠在正式版自己的移速设置、跑动、加速药水之上。
- **控制触发**：`GetStun` / `OnResponseStunState` / `ApplyStun` 覆盖所有眩晕类（粉笔、香蕉、剑、老师斩击、电击），`CatchUnit` 覆盖抓捕/押送，`OnGetCatched` + 绑人消息覆盖捆绑/押送/女老师技能。
- **被控时禁止虚化**：已经眩晕、被抓、被绑或挂在老师身上时，按 `V` 无效、自动触发也会跳过，避免把老师的挂人流程打断导致卡住。
- **时缓/变暗是本地 `Time.timeScale` + 屏幕叠加**，只影响跑 mod 的这台机器；变暗 50%，触发者自己也能看到。觉得晃眼就调 `SlowScale` / `DarkenAlpha`。
- 写轮眼是**离线抠好的 32 帧图集**（`sharingan_atlas.png`，取源片 1.13–2.17s 第一次出现的片段），运行时不做视频解码和绿幕抠像。
- **普通虚化**：图集第 1–5 帧循环成小眼睛，配合 `normal.wav`（新素材 8.25–9.55s 的低频段）。
- **完美虚化**：图集 0–31 帧的放大动画，音效在 `sharingan.wav`（原版）和 `perfect_alt.wav`（新素材 7.45–8.45s）之间随机。
- 触发、图集动画、音效同时开始；观察者收到 FX 后也会播同一条音效。
- **写轮眼位置/朝向**：竖直放在触发者背后、像背饰；每个客户端都让它朝向自己的镜头（billboard），所以从哪个方向看都是正对的眼睛，不再只朝伤害来源或人物 forward。
- `EyeScale` 是眼睛直径相对模型最大边的倍数：`1.25` 约等于「比模型大一圈」，`1.0` 与模型同高。

## 调试

- 下面这些都要先按 `F6` 把 mod 打开才会触发。
- `EyePreviewKey = F11`：在**自己身上**本地预览一次写轮眼（只自己可见），用来调 `EyeScale` 和位置。
- `AutoPreviewAfter = 8`：启动 8 秒后自动放一次完美虚化，不用真的被粉笔打。
- `Screenshot = true`：自动截图到 `BepInEx\plugins\PerfectVanish\preview.png`。

## 已知限制

- 适配**正式版 build 26775687**（2026-11-10 更新，Unity 2022.3.62f3）；游戏更新后方法签名可能变化，重新跑工程里的 `VerifyTargets` 就知道哪里失效。
- 客户端侧（非房主）无法真正免疫，这是房主权威决定的。
- 写轮眼只对**装了 mod 的客户端**可见；没装的人只有文字通知，不会看到图案。

## 卸载

删掉游戏根目录的 `winhttp.dll`、`doorstop_config.ini`、`.doorstop_version`，以及整个 `BepInEx` 文件夹。

## 注意

只建议在私人房间、和朋友约定好的情况下使用。写轮眼素材来自你提供的《火影手游》漂泊带土绿幕片段，已离线抠成透明图集，仅本机渲染。
