param(
    [string]$GameDir = ""
)

$ErrorActionPreference = "Stop"

if (-not $GameDir) {
    $GameDir = Read-Host "请输入 Worst Class Ever 游戏根目录（包含 Worst Class Ever.exe）"
}

$GameDir = $GameDir.Trim().Trim('"')
if (-not (Test-Path (Join-Path $GameDir "Worst Class Ever.exe"))) {
    throw "这个目录里没有 Worst Class Ever.exe：$GameDir"
}

if (Get-Process -Name "Worst Class Ever" -ErrorAction SilentlyContinue) {
    throw "请先关闭游戏，再运行安装脚本。"
}

$source = $PSScriptRoot

Copy-Item (Join-Path $source "winhttp.dll") $GameDir -Force
Copy-Item (Join-Path $source "doorstop_config.ini") $GameDir -Force
Copy-Item (Join-Path $source ".doorstop_version") $GameDir -Force

$bep = Join-Path $GameDir "BepInEx"
New-Item -ItemType Directory -Force (Join-Path $bep "core") | Out-Null
New-Item -ItemType Directory -Force (Join-Path $bep "plugins\PerfectVanish") | Out-Null

Copy-Item (Join-Path $source "BepInEx\core\*") (Join-Path $bep "core") -Force -Recurse
Copy-Item (Join-Path $source "BepInEx\plugins\PerfectVanish\*") (Join-Path $bep "plugins\PerfectVanish") -Force -Recurse

Write-Host ""
Write-Host "安装完成：$GameDir" -ForegroundColor Green
Write-Host "启动游戏后：F6 开启模组，F5 打开设置。" -ForegroundColor Yellow
Write-Host "日志：$bep\LogOutput.log"
