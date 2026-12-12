# Uji batas panjang nama di mesin. Hanya ID 99901. Tanpa hapus, jari tidak disentuh.
# Dijalankan dengan Windows PowerShell 32-bit: -Ip <alamat mesin Showroom>
param([Parameter(Mandatory=$true)][string]$Ip, [int]$Port = 4370, [string]$Id = "99901")
if ($Id -ne "99901") { Write-Host "BERHENTI: skrip ini hanya untuk ID 99901."; return }

function Sambung {
    $z = New-Object -ComObject zkemkeeper.ZKEM
    if (-not $z.Connect_Net($Ip, $Port)) { return $null }
    return $z
}
function Baca($z) {
    $n = ""; $pw = ""; $pv = 0; $en = $false
    [void]$z.ReadAllUserID(1)
    $ok = $z.SSR_GetUserInfo(1, $Id, [ref]$n, [ref]$pw, [ref]$pv, [ref]$en)
    return @{ Ada = $ok; Nama = [string]$n; Pw = [string]$pw; Priv = [int]$pv; En = [bool]$en }
}
function Tulis($z, $nama, $s) {
    $ok = $z.SSR_SetUserInfo(1, $Id, $nama, $s.Pw, $s.Priv, $s.En)
    [void]$z.RefreshData(1)
    return $ok
}

$z = Sambung
if ($z -eq $null) { Write-Host "GAGAL tersambung ke mesin."; return }
$awal = Baca $z
Write-Host ("Sebelum: ada=" + $awal.Ada + " nama=[" + $awal.Nama + "] priv=" + $awal.Priv + " aktif=" + $awal.En)
if (-not $awal.Ada) { $awal.Pw = ""; $awal.Priv = 0; $awal.En = $true }
if ($awal.Priv -ne 0) { Write-Host "BERHENTI: 99901 punya privilege bukan User. Tidak diubah."; [void]$z.Disconnect(); return }

$abc = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"
$hasil = @()
foreach ($p in @(24, 25, 30, 40)) {
    $nama = ($abc * 2).Substring(0, $p)
    $ok = $false
    try { $ok = Tulis $z $nama $awal } catch { Write-Host ("  galat COM saat menulis " + $p + ": " + $_.Exception.Message) }
    [void]$z.Disconnect(); Start-Sleep -Seconds 2
    $z = Sambung
    if ($z -eq $null) { Write-Host "GAGAL sambung ulang."; return }
    $b = Baca $z
    $hasil += [pscustomobject]@{ Dikirim = $p; Diterima = $ok; Tersimpan = $b.Nama.Length; Isi = $b.Nama }
    Write-Host ("Kirim " + $p + " huruf: diterima=" + $ok + ", tersimpan=" + $b.Nama.Length + " huruf [" + $b.Nama + "]")
}

# Pulihkan
$pulih = "UJI"; if ($awal.Ada -and $awal.Nama.Length -gt 0) { $pulih = $awal.Nama }
[void](Tulis $z $pulih $awal)
[void]$z.Disconnect(); Start-Sleep -Seconds 2
$z = Sambung
if ($z -ne $null) { $c = Baca $z; Write-Host ("Akhir: nama=[" + $c.Nama + "] priv=" + $c.Priv + " aktif=" + $c.En); [void]$z.Disconnect() }
Write-Host ""; Write-Host "RINGKASAN"; $hasil | Format-Table Dikirim, Diterima, Tersimpan -AutoSize
