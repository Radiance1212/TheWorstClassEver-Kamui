# 构建 / 开发

## 环境

- Windows 10/11
- .NET SDK 9（`dotnet --version`）
- .NET Framework 4.7.2 Targeting Pack（VS 安装器或独立包）
- Steam 正式版游戏（默认路径 `D:\steam\steamapps\common\Worst Class Ever`）
- 游戏根目录已装 BepInEx 5.4.23.4（仓库 `dist/PerfectVanish` 里带了一份）

## 构建

```powershell
dotnet build .\src\PerfectVanish\PerfectVanish.csproj -c Release `
  -p:GameDir="D:\steam\steamapps\common\Worst Class Ever"
```

- `GameDir` 指向游戏根目录；`GameManaged` 自动变成 `<GameDir>\Worst Class Ever_Data\Managed`。
- `BepCore` 默认优先用 `<GameDir>\BepInEx\core`；没有时退回 `dist\PerfectVanish\BepInEx\core`。
- 产物：`src\PerfectVanish\bin\Release\PerfectVanish.dll`。

## 校验补丁目标

游戏每次更新后先跑：

```powershell
dotnet run --project .\tools\VerifyTargets -c Release -- `
  "D:\steam\steamapps\common\Worst Class Ever\Worst Class Ever_Data\Managed\Assembly-CSharp.dll"
```

期望最后一行 `ALL TARGETS OK`。`FAIL` 的项就是需要重新适配的签名。

## 打包发布

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\package.ps1 -Version 0.1.7
```

脚本会：

1. Release 构建；
2. 把 DLL 同步到 `dist\PerfectVanish\BepInEx\plugins\PerfectVanish`；
3. 检查 `dist` 里的 BepInEx/素材是否齐全；
4. 压缩成 `deliverables\PerfectVanish-v0.1.7.zip`；
5. 生成同名 `.sha256`。

## 目录约定

- `dist/PerfectVanish/` 是**运行时母版**（BepInEx + 插件 + 素材），发布包直接压它。
- 素材（图集/音效）只放在 `dist/.../plugins/PerfectVanish/`，源码不重复存。
- `analysis/`、`deliverables/` 已在 `.gitignore` 里，避免把几十 MB 的 IL 转储和压缩包提交进 git。

## 适配新版本的流程

1. 用 `tools/IlDump` 重新导出 `Assembly-CSharp` 的类型/IL；
2. 对比 `Patches.cs` 的目标签名；
3. 改代码 + `VerifyTargets`；
4. 构建、进游戏验证；
5. 更新 `CHANGELOG.md` 和 README 的 build 号；
6. 打包、发 Release。
