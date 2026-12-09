# Menambah, memeriksa, atau membersihkan ID uji 99901 dan 99902 di user_master lokal.
# Tanpa parameter = DRY-RUN (hanya membaca). -Terapkan = tulis (dengan cadangan). -Bersihkan = hapus ID uji bertanda sumber 'uji'.
param([switch]$Terapkan, [switch]$Bersihkan)
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$akar = Split-Path $dir -Parent
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "csc.exe tidak ditemukan: $csc" }
if ($Terapkan -and $Bersihkan) { throw "Pilih salah satu: -Terapkan atau -Bersihkan." }
$bin = Join-Path $akar "bin"
New-Item -ItemType Directory -Force -Path $bin | Out-Null
if (-not (Test-Path (Join-Path $bin "System.Data.SQLite.dll"))) { Copy-Item (Join-Path $akar "lib\*") $bin -Recurse -Force }
& $csc /nologo /platform:x86 /target:exe "/out:$bin\PasangMasterUji.exe" /r:System.dll /r:System.Core.dll "/r:$akar\lib\System.Data.SQLite.dll" "$dir\PasangMasterUji.cs"
if ($LASTEXITCODE -ne 0) { Write-Host "Kompilasi GAGAL"; exit 1 }
$db = Join-Path $bin "data\db\hdt.sqlite"
if (-not (Test-Path $db)) { throw "Database tidak ditemukan: $db" }
$mode = "dry"
if ($Terapkan) { $mode = "terapkan" }
if ($Bersihkan) { $mode = "bersihkan" }
if ($mode -ne "dry") {
  if (Get-Process -Name "HrisDeviceTool" -ErrorAction SilentlyContinue) { throw "Tutup HrisDeviceTool.exe dulu sebelum menulis ke database." }
  $cad = Join-Path (Split-Path $db -Parent) ("hdt_sebelum_master_uji_" + (Get-Date -Format "yyyyMMdd_HHmmss") + ".sqlite")
  Copy-Item $db $cad
  Write-Host ("Cadangan: " + $cad)
}
Write-Host ("Mode: " + $mode)
Write-Host ""
& "$bin\PasangMasterUji.exe" $db $mode
exit $LASTEXITCODE