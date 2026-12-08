# Mengompilasi seluruh src (tanpa Program.cs) bersama uji pembuka jari, lalu menjalankannya.
# Memakai database SQLite di memori dengan data fiktif. Tidak menyentuh mesin atau database asli.
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$akar = Split-Path $dir -Parent
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "csc.exe tidak ditemukan: $csc" }
$bin = Join-Path $akar "bin"
New-Item -ItemType Directory -Force -Path $bin | Out-Null
if (-not (Test-Path (Join-Path $bin "System.Data.SQLite.dll"))) { Copy-Item (Join-Path $akar "lib\*") $bin -Recurse -Force }
$src = Get-ChildItem (Join-Path $akar "src") -Filter *.cs | Where-Object { $_.Name -ne "Program.cs" } | ForEach-Object { $_.FullName }
$cscArgs = @('/nologo', '/platform:x86', '/target:exe', "/out:$bin\UjiJariMaster.exe",
  '/r:System.dll', '/r:System.Core.dll', '/r:System.Xml.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll',
  '/r:Microsoft.CSharp.dll', "/r:$akar\lib\System.Data.SQLite.dll", '/r:System.Web.Extensions.dll', "$dir\UjiJariMaster.cs") + $src
& $csc $cscArgs
if ($LASTEXITCODE -ne 0) { Write-Host "Kompilasi GAGAL"; exit 1 }
Write-Host "Kompilasi OK. Menjalankan uji..."
Write-Host ""
& "$bin\UjiJariMaster.exe"
exit $LASTEXITCODE