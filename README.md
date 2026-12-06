# PerfectVanish / 完美虚化

《我带过的最差一届》（Worst Class Ever，Steam AppID **5175310**）的 BepInEx 5 插件。
粉笔/技能命中学生的瞬间触发「完美虚化」：取消控制、短暂无敌 + 加速，并伴随时缓、压暗、紫光和写轮眼表现。

> 当前适配：正式版 **build 26775687**（Unity 2022.3.62f3 / Mono）。
> 只支持 Steam 正式版；试玩版 API 不同，未适配。

![写轮眼](docs/images/sharingan.png)

![演示](docs/images/preview.png)

## 功能

- **普通虚化**：按下 `V` 进入，1.5 秒无敌 + ×1.2 加速，小写轮眼 + 低频音效。
- **完美虚化**：按下后 0.3 秒内被控制才升级，3 秒无敌 + ×1.5 加速，大写轮眼放大 + 紫光 + 时缓；音效在原版/新素材之间随机。
- **控制全覆盖**：粉笔、香蕉、剑、老师近战/斩击、电击、抓捕、捆绑/押送、女老师绑人技能都会触发。
- **被控保护**：已经眩晕/被抓/被绑时按 `V` 无效，不会打断老师的挂人流程。
- **多人同步**：客户端虚化会通知房主，房主在服务端吞掉控制，不会出现“自己能动、别人看你倒地”的分叉。
- **数值房主权威**：CD、时长、倍率、判定窗口、次数由房主同步；成员设置页的数值滑条锁定。
- **设置页**：`F5` 打开，可调开关、CD、触发键、判定窗口、普通/完美时长与倍率、单局次数、广播台词、作用范围。
- **火遁原型**：按 `R` 发射红色球体，命中后 0.5 秒烟雾 + 老师眩晕（默认 3 秒）；详见 [docs/FIREBALL.md](docs/FIREBALL.md)。

## 安装（玩家）

1. 下载 Releases 里的 `PerfectVanish-v0.2.1.zip`。
2. 解压后把里面的文件复制到游戏根目录，和 `Worst Class Ever.exe` 同级（覆盖 `BepInEx`、`winhttp.dll` 等）。
3. 启动游戏，进房间后按 **`F6`** 开启（默认关闭），按 **`F5`** 打开设置页。

详细步骤和卸载见 [docs/INSTALL.md](docs/INSTALL.md)。

## 按键

| 键 | 作用 |
| --- | --- |
| `F5` | 设置页面 |
| `F6` | 开/关整个 mod |
| `V` | 普通虚化（Key / KeyCooldown 模式） |
| `F7` | 切换模式：Auto → Key → KeyCooldown |
| `F8` | 预览完美虚化（会给其他人广播） |
| `F9` | HUD 开关 |
| `F10` | 只发通知，不触发虚化（联机自检） |
| `F11` | 本地预览写轮眼（调大小/位置） |
| `R` | 火遁原型（房主） |

## 从源码构建

前置：

- Windows + .NET SDK（含 .NET Framework 4.7.2 Targeting Pack）
- 正式版游戏本体
- 游戏根目录安装 BepInEx 5.4.23.4（本仓库 `dist/` 里带了一份）

```powershell
dotnet build .\src\PerfectVanish\PerfectVanish.csproj -c Release -p:GameDir="D:\steam\steamapps\common\Worst Class Ever"
dotnet run --project .\tools\VerifyTargets -c Release -- "D:\steam\steamapps\common\Worst Class Ever\Worst Class Ever_Data\Managed\Assembly-CSharp.dll"
```

更完整的说明见 [docs/BUILD.md](docs/BUILD.md)。打包发布用：

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\package.ps1 -Version 0.2.1
```

## 目录

```
src/PerfectVanish/     插件源码
tools/IlDump/          反编译辅助
tools/VerifyTargets/   游戏更新后校验 Harmony 目标
tools/package.ps1      构建 + 打包 + SHA256
dist/PerfectVanish/    运行时目录（BepInEx + 插件 + 素材）
docs/                  安装、构建、发布说明
```

## 分发与创意工坊

- **推荐**：GitHub Releases 发 zip；Steam 社区写一篇 **指南（Guide）** 放下载链接和安装步骤。
- **Steam 创意工坊**：本作有原生 mod 框架（`WorstClassEver.Modding`，`mod.json` + `IMod` 程序集）。
  BepInEx 版不能直接上传；仓库里另有原生版（`src/PerfectVanish.Native`）和成品
  `deliverables/workshop/PerfectVanish`，用官方 `WorstClassEver.WorkshopUploader.exe` 发布。
  详见 [docs/WORKSHOP.md](docs/WORKSHOP.md)。

## 已知限制

- 没装 mod 的客户端看不到写轮眼/紫光，也不会被时缓；普通播报只给自己，完美播报由每个装了 mod 的客户端本地显示。
- 房主没装 mod 时，客户端不会单方面隐藏眩晕（防止不同步），虚化只有本地视觉。
- 游戏更新后签名可能变化，先跑 `tools/VerifyTargets`。

## 许可

代码 MIT；写轮眼图集/音效来自《火影忍者手游》素材的二创，**不在 MIT 范围内**，仅供非商业粉丝使用。
详见 [LICENSE](LICENSE) 和 [THIRD-PARTY-NOTICES](dist/PerfectVanish/THIRD-PARTY-NOTICES.txt)。
