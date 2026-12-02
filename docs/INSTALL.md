# 安装 / 卸载（玩家）

## 前提

- Steam 正式版《我带过的最差一届》，版本 **build 26775687**（2026-11-10 更新）。
- 游戏能正常启动一次。
- 建议先关掉游戏再装。

## 安装

1. 下载 `PerfectVanish-v0.1.9.zip`。
2. 右键 → 全部解压。
3. 把解压出来的文件**直接**复制到游戏根目录，和 `Worst Class Ever.exe` 同级（不要连外层文件夹一起）：
   - `winhttp.dll`
   - `doorstop_config.ini`
   - `.doorstop_version`
   - `BepInEx\`（整个文件夹）
4. 启动游戏。第一次进房间后按 **`F6`** 开启模组（默认是关闭的）。
5. 按 **`F5`** 打开设置页。

也可以双击包里的 `install.bat`，按提示填游戏目录，脚本会帮你复制。

## 确认装好了

- 游戏根目录出现 `BepInEx\LogOutput.log`。
- 日志里能看到：

```
[Vanish] Harmony patches applied (11 ok, 0 failed)
[Vanish] loaded  scope=LocalPlayer mode=Key
```

- 进房间左上角出现 `[Vanish] ...` HUD（按 F9 可关）。
- 按 F11 能在自己身上看到写轮眼预览。

## 联机说明

- **每个人分别安装**：只有装了 mod 的人自己能触发虚化。
- 触发时：
  - 装了 mod 的其他人：看得到写轮眼/紫光，并被本地时缓。
  - 没装 mod 的人：看不到写轮眼/紫光，也不会被时缓；普通/完美播报都只在本机显示。
- 房主装 mod 时，客户端虚化会由房主在服务端同步拦截；房主没装时客户端不会单方面隐藏眩晕（防止战况分叉）。

## 卸载

删掉游戏根目录的：

- `winhttp.dll`
- `doorstop_config.ini`
- `.doorstop_version`
- `BepInEx\` 整个文件夹

存档不受影响。

## 常见问题

**进游戏没反应 / 没有 HUD**
- 按 `F6` 打开；默认关闭。
- 看 `BepInEx\LogOutput.log` 是否有 `[Vanish] loaded`。

**Windows 提示 winhttp.dll 有风险**
- 这是 BepInEx 的注入代理，属于正常文件；加信任即可。不放心可以只保留 `dist` 里的官方 BepInEx。

**游戏更新后失效**
- 开发侧跑 `tools/VerifyTargets` 检查签名；玩家侧等新版本。

**朋友看不到写轮眼**
- 确认他也装了同一个 mod；没装只能看到文字。
