# Menyusun template_master dari template_jari. Bawaan: pratinjau. Tulis: .\tulis_template_master.ps1 -Tulis
# Tidak menyentuh mesin absensi. Meminta kata sandi akun yang punya akses template (manager ke atas).
param([string]$Db = "", [switch]$Tulis)
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$akar = Split-Path $dir -Parent
if ($Db -eq "") { $Db = Join-Path $akar "bin\data\db\hdt.sqlite" }
if (-not (Test-Path $Db)) { Write-Host "Database tidak ditemukan: $Db"; return }
if ($Tulis) {
    if (Get-Process -Name "HrisDeviceTool" -ErrorAction SilentlyContinue) {
        Write-Host "GAGAL: tutup HrisDeviceTool.exe dulu." -ForegroundColor Red
        return
    }
    $cad = Join-Path (Split-Path $Db -Parent) ("hdt_sebelum_template_master_" + (Get-Date -Format "yyyyMMdd_HHmmss") + ".sqlite")
    Copy-Item $Db $cad -Force
    Write-Host ("Cadangan: " + $cad)
}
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
& $csc /nologo /target:exe /platform:x86 "/out:$bin\TulisTemplateMaster.exe" "/reference:$dll" "$dir\TulisTemplateMaster.cs" "$akar\src\TemplateMaster.cs" "$akar\src\TemplateStore.cs" "$akar\src\Crypto.cs"
if ($LASTEXITCODE -ne 0) {
    Write-Host "Kompilasi GAGAL"
} else {
    if ($Tulis) { & "$bin\TulisTemplateMaster.exe" $Db "tulis" } else { & "$bin\TulisTemplateMaster.exe" $Db }
}