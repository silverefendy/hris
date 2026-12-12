# Mengompilasi dan menjalankan uji K3 (perbarui nama di mesin) dengan mesin tiruan.
# Tidak menyentuh mesin sungguhan, database, atau jaringan.
$csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$src = Join-Path $PSScriptRoot "..\src\UbahNamaMesin.cs"
$pen = Join-Path $PSScriptRoot "..\src\PenempatanRencana.cs"
$uji = Join-Path $PSScriptRoot "UjiUbahNama.cs"
$out = Join-Path $env:TEMP "UjiUbahNama.exe"
& $csc /nologo /r:Microsoft.CSharp.dll /out:$out $src $pen $uji
if ($LASTEXITCODE -ne 0) { Write-Host "GAGAL kompilasi."; return }
& $out $src