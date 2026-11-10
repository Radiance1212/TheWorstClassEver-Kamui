param(
    [string]$Version = "0.1.0",
    [string]$GameDir = "D:\steam\steamapps\common\Worst Class Ever"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$project = Join-Path $root "src\PerfectVanish\PerfectVanish.csproj"
$dist = Join-Path $root "dist\PerfectVanish"
$plugin = Join-Path $dist "BepInEx\plugins\PerfectVanish"
$outDir = Join-Path $root "deliverables"
$zip = Join-Path $outDir "PerfectVanish-v$Version.zip"

Write-Host "== build ==" -ForegroundColor Cyan
dotnet build $project -c Release --nologo -p:GameDir="$GameDir"
if ($LASTEXITCODE -ne 0) { throw "build failed" }

Copy-Item (Join-Path $root "src\PerfectVanish\bin\Release\PerfectVanish.dll") (Join-Path $plugin "PerfectVanish.dll") -Force

$required = @(
    (Join-Path $dist "winhttp.dll"),
    (Join-Path $dist "doorstop_config.ini"),
    (Join-Path $dist ".doorstop_version"),
    (Join-Path $dist "BepInEx\core\BepInEx.dll"),
    (Join-Path $plugin "PerfectVanish.dll"),
    (Join-Path $plugin "sharingan_atlas.png"),
    (Join-Path $plugin "sharingan.wav"),
    (Join-Path $plugin "perfect_alt.wav"),
    (Join-Path $plugin "normal.wav")
)
foreach ($f in $required) {
    if (-not (Test-Path $f)) { throw "missing runtime file: $f" }
}

Write-Host "== package ==" -ForegroundColor Cyan
New-Item -ItemType Directory -Force $outDir | Out-Null
if (Test-Path $zip) { Remove-Item $zip -Force }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $dist, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

$hash = (Get-FileHash $zip -Algorithm SHA256).Hash
"$hash  $(Split-Path -Leaf $zip)" | Set-Content -Path ($zip + ".sha256") -Encoding ASCII

Write-Host ""
Write-Host "zip : $zip" -ForegroundColor Green
Write-Host "size: $((Get-Item $zip).Length) bytes"
Write-Host "sha : $hash"
