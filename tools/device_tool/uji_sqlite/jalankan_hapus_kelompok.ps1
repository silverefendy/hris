$akar = Split-Path $PSScriptRoot -Parent
$csc = "$env:windir\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$exe = Join-Path $env:TEMP 'uji_hapus_kelompok.exe'
if (Test-Path $exe) { Remove-Item $exe }
& $csc /nologo "/out:$exe" "$akar\src\KirimMesinPilih.cs" "$akar\src\HapusMesinPilih.cs" "$akar\src\HapusMesinKelompok.cs" "$PSScriptRoot\UjiHapusKelompok.cs"
if (Test-Path $exe) { & $exe }