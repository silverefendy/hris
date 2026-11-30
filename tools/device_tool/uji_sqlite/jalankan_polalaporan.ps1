# Mengompilasi dan menjalankan uji perbandingan Laporan Harian lewat pola. Berdiri sendiri.
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$akar = Split-Path $dir -Parent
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
& $csc /nologo /target:exe /platform:x86 "/out:$bin\UjiPolaLaporan.exe" "/reference:$dll" /reference:System.Web.Extensions.dll "$dir\UjiPolaLaporan.cs" "$akar\src\Db.cs" "$akar\src\ShiftDb.cs" "$akar\src\PolaDb.cs" "$akar\src\LaporanHarian.cs" "$akar\src\HitungHarian.cs"
if ($LASTEXITCODE -ne 0) { Write-Host "Kompilasi GAGAL"; exit 1 }
Write-Host "Kompilasi OK. Menjalankan uji..."
Write-Host ""
& "$bin\UjiPolaLaporan.exe"
exit $LASTEXITCODE