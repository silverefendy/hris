# Diagnosa karyawan aktif vs ID lama (hanya membaca).
param([string]$Db = "")
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$akar = Split-Path $dir -Parent
if ($Db -eq "") { $Db = Join-Path $akar "bin\data\db\hdt.sqlite" }
$lib = Join-Path $akar "lib"
$dll = Join-Path $lib "System.Data.SQLite.dll"
$nat = Join-Path $lib "x86\SQLite.Interop.dll"
if (-not (Test-Path $dll) -or -not (Test-Path $nat)) { Write-Host "Pustaka belum ada di $lib."; return }
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
$bin = Join-Path $dir "bin"
New-Item -ItemType Directory -Force -Path $bin, (Join-Path $bin "x86") | Out-Null
Copy-Item $dll $bin -Force
Copy-Item $nat (Join-Path $bin "x86") -Force
Copy-Item $nat $bin -Force
& $csc /nologo /target:exe /platform:x86 "/out:$bin\DiagAktif.exe" "/reference:$dll" "$dir\DiagAktif.cs"
if ($LASTEXITCODE -ne 0) { Write-Host "Kompilasi GAGAL" } else { & "$bin\DiagAktif.exe" $Db }