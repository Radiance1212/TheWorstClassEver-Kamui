# 完美虚化 / Perfect Vanish 0.4.0

《我带过的最差一届》正式版（Steam App ID 5175310，build 26775687）的 BepInEx 插件：
粉笔/控制命中的瞬间触发「完美虚化」——取消这次控制、短暂无敌 + 加速，
并附带时缓、压暗、紫光和写轮眼表现；另有火遁与 8 段可选音乐。

> 首次安装默认**关闭**。进游戏按 `F6` 开启，按 `F10` 打开设置页。

## 效果

| 项目 | 默认值 | 说明 |
| --- | --- | --- |
| 普通虚化 | 1.5 秒 / ×1.2 | 按下触发键立刻进入的较短相位，小眼睛 + 低频音效 |
| 完美虚化 | 3 秒 / ×1.5 | 按下后 0.3 秒内被控制才升级：本次控制无效，并触发大眼动画 + 紫光 + 时缓 |
| 完美窗口 | 0.3 秒 | 按下后这么久内被控制才算完美 |
| 单局完美次数 | 0（无限） | 每次换场景 / 换角色重置 |
| 冷却 | 8 秒 | 仅 KeyCooldown 模式（Auto 可选开启） |
| 时缓 | 0.35× / 0.6 秒 | 触发瞬间全局慢放，随后缓回 |
| 变暗 | 50% | 本地屏幕压暗 |
| 紫光 | 点光源 | 贴在虚化角色身上 |
| 写轮眼 | 装了 mod 的客户端可见 | 完美大眼竖直贴在触发者身后；普通虚化是小眼睛 |
| 控制触发 | 全部 | 粉笔、香蕉、剑、老师近战/斩击、抓捕、捆绑、电击等 |
| 完美播报 | 房主原生横幅 | 由房主用 `ElevatorTip_S2C` 发给房间内所有人；普通播报只在本机左上角 |
| 音乐 | 8 段 | 平时只在本机播放；全场只剩一个玩家存活时，该玩家播放/停止会广播给所有装了 mod 的客户端 |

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
      ├─ normal.wav
      ├─ fireball_explosion.wav
      ├─ music_3c.wav / music_caozuo.wav / music_shengji.wav / music_lala.wav
      ├─ music_meiyoulao.wav / music_xinsiyanhuo.wav / music_ruguoyi.wav / music_jiangjie.wav
      └─ music_map.txt
```

也可以双击 `install.bat`，按提示填游戏目录；或：

```powershell
powershell -ExecutionPolicy Bypass -File .\install.ps1 -GameDir "D:\steam\steamapps\common\Worst Class Ever"
```

启动游戏后按 **`F6`** 开启（默认关闭），按 **`F10`** 打开设置。
首次运行会生成 `BepInEx\config\com.deepseek.perfectvanish.cfg`。

## 按键

| 键 | 作用 |
| --- | --- |
| `F10` | 打开/关闭设置页面（含音乐与火遁设置；旧配置的 `F5` 自动迁移） |
| `F6` | 开/关整个 mod（默认关闭） |
| `V` | 虚化（Key / KeyCooldown 模式；可在设置页改绑） |
| `F7` | 局内循环切模式：Auto → Key → KeyCooldown |
| `F8` | 预览一次完美虚化 |
| `F9` | 显示/隐藏 HUD |
| `R` | 火遁（可在设置页改绑） |

旧版的 `F10` 联机自检与 `F11` 本地写轮眼预览已经移除。

## 设置页面（F10）

局内按 `F10` 打开，鼠标操作，`Esc` 或「关闭」退出；打开时角色会停住。
所有改动即时写入 `BepInEx\config\com.deepseek.perfectvanish.cfg`。

可以调：

- 开启模组
- 虚化 CD（秒）
- 触发按键（点一下再按任意键改绑）
- 判定窗口（秒）
- 普通虚化时长 / 加速倍率
- 完美虚化时长 / 加速倍率
- 单局完美次数（0 = 无限）
- 释放台词、触发台词（`{0}` = 玩家名）
- 火遁 CD / 范围 / 眩晕时长 / 飞行速度 / 火遁按键
- 歌曲选择（8 首循环切换）+「播放」+「停止」

数值滑条在非房主端禁用，以房主同步的数值为准（房主每 10 秒下发一次）。

## 音乐

内置 8 段音乐：

`3c认证 / 操作 / 无限的生机 / 拉拉又扯扯 / 没有老 / 心似烟火 / 如果可以 / 讲解使之歌`

- 平时点「播放」只在本机响，点「停止」只停本机；
- **全场只剩一个玩家单位存活**时，该玩家播放/停止会广播给所有装了 mod 的客户端；
- 客户端请求由房主校验存活人数后广播；
- 未装 mod 的客户端没有音频文件，听不到；
- 截取区间见插件目录 `music_map.txt`。

## 三种模式

- **Auto**：每次被控都直接完美（消耗单局次数）。
- **Key**：按 `V` 先进入普通虚化；按下后的 0.3 秒内被控才升级为完美。
- **KeyCooldown**：同 Key，但按下后进入冷却（默认 8 秒）。

## 联机

- **每个人分别安装**：只有装了 mod 的玩家能触发虚化。
- **房主同步拦截**：客户端按下 `V` 时把普通/完美 FX 请求发给房主，房主在服务端吞掉眩晕/抓捕/捆绑/墨水瓶/电击，其他客户端不会再看到你倒地。
- **数值以房主为准**：CD、普通/完美时长与倍率、判定窗口、次数、时缓参数由房主每 10 秒下发；成员设置页的数值滑条锁定。
- **装了 mod 的其他人**：会看到写轮眼 + 紫光，并且本地也会时缓/压暗。
- **没装 mod 的人**：看不到写轮眼/紫光，也不会被时缓；完美播报的文字由房主用游戏原生横幅发出。
- **房主没装 mod 时**：无法保证服务端吞掉控制，虚化可能只有本地视觉。
- **玩家抓取**：所有客户端收到 FX 后都会标记保护，老师客户端也会拦住 `CatchComponent.CatchUnit`；同帧已抓住的会立即释放。

## 火遁

按 `R` 发射橙红色球体，命中后产生爆炸粒子并眩晕老师（默认 3 秒）。
所有装了 mod 的玩家都能释放，房主校验冷却与命中；只保留 Unity 特效。
详见 `docs\FIREBALL.md`（仓库内）。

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
MenuKey = F10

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

[Music]
Track = 0
Volume = 0.7

[Fireball]
Key = R
Cooldown = 5
Speed = 24
StunDuration = 3
Radius = 4
EffectVersion = Unity

[Debug]
AutoPreviewAfter = 0
Screenshot = false
MenuOnStart = false
```

完整列表以 `BepInEx\config\com.deepseek.perfectvanish.cfg` 为准。
`Scope`、`SteamIds`、`Fireball.EffectVersion` 等旧字段仍会被写出以兼容旧配置，但设置页已不再显示对应按钮。

## 调试

- `AutoPreviewAfter = 8`：启动 8 秒后自动放一次完美虚化。
- `Screenshot = true`：自动截图到插件目录 `preview.png`。
- 手动预览用 `F8`；所有调试都要先按 `F6` 打开 mod。

## 已知限制

- 写轮眼、紫光、粒子只对装了 mod 的客户端可见；没装的人只有文字播报。
- 音乐只有装了 mod 的客户端能听到。
- 房主没装 mod 时，客户端无法保证服务端免疫。
- 游戏更新后方法签名可能变化，开发侧先跑 `tools/VerifyTargets`。

## 卸载

删掉游戏根目录的 `winhttp.dll`、`doorstop_config.ini`、`.doorstop_version`，
以及整个 `BepInEx` 文件夹。

## 注意

只建议在私人房间、和朋友约定好的情况下使用。
写轮眼素材来自《火影忍者手游》的二创，仅本机渲染，不在 MIT 许可范围内。
