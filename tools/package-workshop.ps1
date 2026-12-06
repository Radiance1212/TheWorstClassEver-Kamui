param(
    [string]$Version = "0.1.2",
    [string]$GameDir = "D:\steam\steamapps\common\Worst Class Ever"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$proj = Join-Path $root "src\PerfectVanish.Native\PerfectVanish.Native.csproj"
$outDir = Join-Path $root "deliverables\workshop"
$pkg = Join-Path $outDir "PerfectVanish"
$assetsSrc = Join-Path $root "dist\PerfectVanish\BepInEx\plugins\PerfectVanish"
$bepCore = Join-Path $root "dist\PerfectVanish\BepInEx\core"
$zip = Join-Path $root "deliverables\PerfectVanish-Workshop-v$Version.zip"

Write-Host "== native build ==" -ForegroundColor Cyan
dotnet build $proj -c Release --nologo -p:GameDir="$GameDir"
if ($LASTEXITCODE -ne 0) { throw "native build failed" }

if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
New-Item -ItemType Directory -Force $pkg | Out-Null
New-Item -ItemType Directory -Force (Join-Path $pkg "PerfectVanish") | Out-Null

Copy-Item (Join-Path $root "src\PerfectVanish.Native\bin\Release\PerfectVanishNative.dll") $pkg -Force
Copy-Item (Join-Path $root "src\PerfectVanish.Native\mod.json") (Join-Path $pkg "mod.json") -Force

# Do NOT copy 0Harmony/MonoMod: the game ships 0Harmony.dll as a host assembly and the
# uploader rejects a package that contains a host assembly copy.

Copy-Item (Join-Path $assetsSrc "sharingan_atlas.png") (Join-Path $pkg "PerfectVanish") -Force
Copy-Item (Join-Path $assetsSrc "sharingan.wav") (Join-Path $pkg "PerfectVanish") -Force
Copy-Item (Join-Path $assetsSrc "perfect_alt.wav") (Join-Path $pkg "PerfectVanish") -Force
Copy-Item (Join-Path $assetsSrc "normal.wav") (Join-Path $pkg "PerfectVanish") -Force
Copy-Item (Join-Path $assetsSrc "fireball_explosion.wav") (Join-Path $pkg "PerfectVanish") -Force
Get-ChildItem $assetsSrc -Filter "music_*.wav" | Copy-Item -Destination (Join-Path $pkg "PerfectVanish") -Force
Copy-Item (Join-Path $assetsSrc "music_map.txt") (Join-Path $pkg "PerfectVanish") -Force

# Keep the folder publishable as-is, but also produce a zip for backup.
if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($outDir, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

Write-Host ""
Write-Host "workshop folder: $pkg" -ForegroundColor Green
Write-Host "zip            : $zip"
Get-ChildItem $pkg -Recurse -File | Select-Object FullName, Length
