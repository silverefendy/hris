$log = Join-Path $PSScriptRoot 'bin\log'
New-Item -ItemType Directory -Force -Path $log | Out-Null
$daftar = Get-ChildItem $PSScriptRoot -Filter 'jalankan*.ps1' | Sort-Object Name
$gagal = @()
foreach ($f in $daftar) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $f.FullName *> (Join-Path $log ($f.BaseName + '.txt'))
    if ($LASTEXITCODE -ne 0) { $gagal += $f.Name; Write-Host "GAGAL $($f.Name)" } else { Write-Host "OK    $($f.Name)" }
}
Write-Host "Total $($daftar.Count), gagal $($gagal.Count)"
if ($gagal.Count -gt 0) { exit 1 }
