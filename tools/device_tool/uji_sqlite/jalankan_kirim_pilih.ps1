# Mengompilasi dan menjalankan uji logika K1 tahap 1. Tanpa database, tanpa mesin.
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$akar = Split-Path $dir -Parent
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "csc.exe tidak ditemukan: $csc" }
$bin = Join-Path $dir "bin"
New-Item -ItemType Directory -Force -Path $bin | Out-Null
& $csc /nologo /target:exe /platform:x86 "/out:$bin\UjiKirimPilih.exe" "$dir\UjiKirimPilih.cs" "$akar\src\KirimMesinPilih.cs"
if ($LASTEXITCODE -ne 0) { Write-Host "Kompilasi GAGAL"; exit 1 }
Write-Host "Kompilasi OK. Menjalankan uji..."
Write-Host ""
& "$bin\UjiKirimPilih.exe"
exit $LASTEXITCODE