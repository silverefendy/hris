$csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$src = Join-Path $PSScriptRoot "..\src\HapusMesinTulis.cs"
$uji = Join-Path $PSScriptRoot "UjiHapusTulis.cs"
$out = Join-Path $env:TEMP "UjiHapusTulis.exe"
& $csc /nologo /r:Microsoft.CSharp.dll /out:$out $src $uji
if ($LASTEXITCODE -ne 0) { Write-Host "GAGAL kompilasi."; return }
& $out
