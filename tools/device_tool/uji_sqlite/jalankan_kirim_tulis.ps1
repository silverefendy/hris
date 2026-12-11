# Mengompilasi dan menjalankan uji pengirim K1 tahap 2 memakai mesin tiruan.
# Tidak menyentuh mesin sungguhan, database, atau jaringan.
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$akar = Split-Path $dir -Parent
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "csc.exe tidak ditemukan: $csc" }
$bin = Join-Path $dir "bin"
New-Item -ItemType Directory -Force -Path $bin | Out-Null
$sumber = "$akar\src\KirimMesinTulis.cs"
& $csc /nologo /target:exe /platform:x86 /r:System.Core.dll /r:Microsoft.CSharp.dll "/out:$bin\UjiKirimTulis.exe" "$dir\UjiKirimTulis.cs" $sumber "$akar\src\KirimMesinPilih.cs" "$akar\src\CocokJari.cs"
if ($LASTEXITCODE -ne 0) { Write-Host "Kompilasi GAGAL"; exit 1 }
Write-Host "Kompilasi OK. Menjalankan uji..."
Write-Host ""
& "$bin\UjiKirimTulis.exe" $sumber
exit $LASTEXITCODE