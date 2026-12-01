# Laporan dry-run master user dari database lokal (hanya membaca).
# Contoh: .\laporan_master.ps1            .\laporan_master.ps1 -Maks 100            .\laporan_master.ps1 -Nama
param([string]$Db = "", [int]$Maks = 40, [switch]$Nama)
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$akar = Split-Path $dir -Parent
if ($Db -eq "") { $Db = Join-Path $akar "bin\data\db\hdt.sqlite" }
$lib = Join-Path $akar "lib"
$dll = Join-Path $lib "System.Data.SQLite.dll"
$nat = Join-Path $lib "x86\SQLite.Interop.dll"
if (-not (Test-Path $dll) -or -not (Test-Path $nat)) { Write-Host "Pustaka belum ada di $lib."; exit 1 }
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "csc.exe tidak ditemukan: $csc" }
$bin = Join-Path $dir "bin"
New-Item -ItemType Directory -Force -Path $bin, (Join-Path $bin "x86") | Out-Null
Copy-Item $dll $bin -Force
Copy-Item $nat (Join-Path $bin "x86") -Force
Copy-Item $nat $bin -Force
& $csc /nologo /target:exe /platform:x86 "/out:$bin\LaporanMaster.exe" "/reference:$dll" "$dir\LaporanMaster.cs" "$akar\src\MasterUser.cs"
if ($LASTEXITCODE -ne 0) { Write-Host "Kompilasi GAGAL"; exit 1 }
$arg = @($Db, [string]$Maks)
if ($Nama) { $arg += "nama" }
& "$bin\LaporanMaster.exe" @arg
exit $LASTEXITCODE