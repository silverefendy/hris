$csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
$src = Join-Path $PSScriptRoot "..\src\CocokJari.cs"
$uji = Join-Path $PSScriptRoot "UjiCocokJari.cs"
$out = Join-Path $env:TEMP "UjiCocokJari.exe"
& $csc /nologo /out:$out $src $uji
if ($LASTEXITCODE -ne 0) { Write-Host "GAGAL kompilasi."; return }
& $out
