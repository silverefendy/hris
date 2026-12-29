$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$bin = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
$src = Join-Path (Split-Path $PSScriptRoot -Parent) 'src\Retensi.cs'
& $csc /nologo /target:exe "/out:$bin\UjiRetensi.exe" "$PSScriptRoot\UjiRetensi.cs" $src
if ($LASTEXITCODE -ne 0) { Write-Host 'Kompilasi GAGAL'; exit 1 }
& "$bin\UjiRetensi.exe"
exit $LASTEXITCODE
