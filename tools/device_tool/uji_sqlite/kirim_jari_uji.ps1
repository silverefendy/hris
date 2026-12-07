# kirim_jari_uji.ps1 - M6b: menulis SATU jari ke SATU mesin untuk ID uji 999xx.
# Bawaan: PRATINJAU (hanya membaca mesin). Menulis hanya bila diberi -Kirim dan Anda mengetik YA.
# Aplikasi tidak menghapus apa pun di mesin. User yang sudah ada tidak diubah namanya.
#
# Harus dijalankan lewat PowerShell 32-bit mode STA (komponen mesin zkemkeeper adalah 32-bit):
#   & "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -STA -NoProfile -ExecutionPolicy Bypass -File .\kirim_jari_uji.ps1
#   (tambahkan -Kirim di akhir untuk benar-benar menulis)
param(
    [string]$Ip = "10.1.0.217",
    [int]$Port = 4370,
    [string]$Key = "",
    [string]$Id = "99901",
    [int]$Jari = 9,
    [int]$Flag = 1,
    [int]$VersiJari = 10,
    [string]$Nama = "UJI JARI",
    [string]$Berkas = "",
    [switch]$Kirim
)
$ErrorActionPreference = "Stop"
$akar = Split-Path $PSScriptRoot -Parent
if ($Berkas -eq "") { $Berkas = Join-Path $akar "bin\data\cadangan\tmpl_WP 221_99901_jari9.hdttmpl" }

if ([Environment]::Is64BitProcess) {
    Write-Host "GAGAL: ini PowerShell 64-bit. Jalankan dengan perintah berikut:" -ForegroundColor Red
    Write-Host '& "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -STA -NoProfile -ExecutionPolicy Bypass -File .\kirim_jari_uji.ps1'
    return
}
if ([System.Threading.Thread]::CurrentThread.GetApartmentState().ToString() -ne "STA") {
    Write-Host "GAGAL: harus mode STA. Tambahkan -STA pada perintah powershell.exe." -ForegroundColor Red
    return
}
if ($Id -notmatch '^999\d\d$') {
    Write-Host "GAGAL: hanya ID uji 99900 sampai 99999 yang boleh ditulis. ID Anda: $Id" -ForegroundColor Red
    return
}
if ($Jari -lt 0 -or $Jari -gt 9) { Write-Host "GAGAL: nomor jari harus 0 sampai 9." -ForegroundColor Red; return }
if (-not (Test-Path -LiteralPath $Berkas)) { Write-Host "GAGAL: berkas template tidak ada: $Berkas" -ForegroundColor Red; return }

$tmpAsal = ([System.IO.File]::ReadAllText($Berkas)).Trim([char]0).Trim()
if ($tmpAsal.Length -lt 200) { Write-Host "GAGAL: isi berkas template terlalu pendek ($($tmpAsal.Length) karakter)." -ForegroundColor Red; return }

function Hash8([string]$s) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $b = $sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($s))
    $hex = ($b | ForEach-Object { $_.ToString("x2") }) -join ""
    return $hex.Substring(0, 8)
}

$logDir = Join-Path $akar "bin\data\log\tulis_mesin"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$logFile = Join-Path $logDir "tulis_mesin.log"
function Catat([string]$t) {
    $baris = (Get-Date -Format "yyyy-MM-dd HH:mm:ss") + " " + $t
    Add-Content -LiteralPath $logFile -Value $baris -Encoding UTF8
    Write-Host $t
}

Write-Host ""
Write-Host ("Sumber : " + $Berkas)
Write-Host ("         panjang teks " + $tmpAsal.Length + ", hash8 " + (Hash8 $tmpAsal) + " (isi template tidak ditampilkan)")
Write-Host ("Tujuan : mesin " + $Ip + ":" + $Port + ", ID " + $Id + ", jari " + $Jari + ", flag " + $Flag)
Write-Host ""

$zk = New-Object -ComObject zkemkeeper.ZKEM
if ($Key -ne "") { [void]$zk.SetCommPassword([int]$Key) }
if (-not $zk.Connect_Net($Ip, $Port)) {
    $e = 0
    [void]$zk.GetLastError([ref]$e)
    Catat ("GAGAL connect ke " + $Ip + " (kode " + $e + "). Tidak ada yang ditulis.")
    return
}

try {
    $prod = ""
    $fw = ""
    [void]$zk.GetProductCode(1, [ref]$prod)
    [void]$zk.GetFirmwareVersion(1, [ref]$fw)
    $vj = ""
    [void]$zk.GetSysOption(1, "~ZKFPVersion", [ref]$vj)
    $vj = ([string]$vj).Trim([char]0).Trim()
    Write-Host ("Mesin  : tipe " + $prod + ", firmware " + $fw + ", versi jari " + $vj)
    if ($vj -ne [string]$VersiJari) {
        Catat ("BERHENTI: versi jari mesin (" + $vj + ") berbeda dari sumber (" + $VersiJari + "). Tidak ada yang ditulis.")
        return
    }

    $n = ""
    $pw = ""
    [int]$pv = 0
    [bool]$en = $false
    [void]$zk.RefreshData(1)
    $adaUser = $zk.SSR_GetUserInfo(1, $Id, [ref]$n, [ref]$pw, [ref]$pv, [ref]$en)
    if ($adaUser) { Write-Host ("User   : ID " + $Id + " SUDAH ADA di mesin (nama '" + ([string]$n).Trim([char]0).Trim() + "'). Namanya tidak diubah.") }
    else { Write-Host ("User   : ID " + $Id + " belum ada di mesin. Akan dibuat dengan nama '" + $Nama + "', privilege 0 (user biasa).") }

    $f0 = 0
    $t0 = ""
    $l0 = 0
    $adaTmp = $zk.GetUserTmpExStr(1, $Id, $Jari, [ref]$f0, [ref]$t0, [ref]$l0)
    $t0s = ""
    if ($t0) { $t0s = ([string]$t0).Trim([char]0).Trim() }
    if ($adaTmp -and $t0s.Length -gt 0) {
        Write-Host ("Jari   : jari " + $Jari + " SUDAH ADA di mesin (hash8 " + (Hash8 $t0s) + "). Akan ditimpa bila Anda lanjut.")
    } else {
        Write-Host ("Jari   : jari " + $Jari + " belum ada di mesin.")
    }

    if (-not $Kirim) {
        Write-Host ""
        Write-Host "PRATINJAU selesai. Tidak ada yang ditulis. Tambahkan -Kirim untuk menulis." -ForegroundColor Yellow
        Catat ("pratinjau " + $Ip + " ID " + $Id + " jari " + $Jari + ": tidak menulis")
        return
    }

    Write-Host ""
    $jawab = Read-Host ("Ketik YA untuk menulis ID " + $Id + " jari " + $Jari + " ke mesin " + $Ip)
    if ($jawab -ne "YA") {
        Catat ("dibatalkan oleh pengguna (" + $Ip + " ID " + $Id + ")")
        return
    }

    [void]$zk.EnableDevice(1, $false)
    try {
        if (-not $adaUser) {
            $okU = $zk.SSR_SetUserInfo(1, $Id, $Nama, "", 0, $true)
            if (-not $okU) {
                $e = 0
                [void]$zk.GetLastError([ref]$e)
                throw ("SSR_SetUserInfo gagal (kode " + $e + ")")
            }
            Catat ("user " + $Id + " dibuat di " + $Ip)
        }
        $okT = $zk.SetUserTmpExStr(1, $Id, $Jari, $Flag, $tmpAsal)
        if (-not $okT) {
            $e = 0
            [void]$zk.GetLastError([ref]$e)
            throw ("SetUserTmpExStr gagal (kode " + $e + ")")
        }
        [void]$zk.RefreshData(1)
        Catat ("jari " + $Jari + " ditulis ke " + $Ip + " untuk ID " + $Id + " (hash8 " + (Hash8 $tmpAsal) + ")")
    } finally {
        [void]$zk.EnableDevice(1, $true)
    }

    $f1 = 0
    $t1 = ""
    $l1 = 0
    $okB = $zk.GetUserTmpExStr(1, $Id, $Jari, [ref]$f1, [ref]$t1, [ref]$l1)
    $balik = ""
    if ($t1) { $balik = ([string]$t1).Trim([char]0).Trim() }
    Write-Host ""
    if ($okB -and $balik -eq $tmpAsal) {
        Catat ("BACA BALIK: SAMA PERSIS (flag " + $f1 + ", panjang " + $l1 + ")")
    } else {
        Catat ("BACA BALIK: BEDA atau tidak terbaca (terbaca " + $balik.Length + " karakter, hash8 " + $(if ($balik.Length -gt 0) { Hash8 $balik } else { "-" }) + ", flag " + $f1 + ")")
    }
    Write-Host ""
    Write-Host ("LANGKAH BERIKUT: tempelkan jari " + $Jari + " (kelingking kanan bila jari 9) di mesin " + $Ip + ".") -ForegroundColor Green
    Write-Host ("Bila berhasil, layar mesin menampilkan ID " + $Id + ". Itulah bukti jari bisa dipindahkan antar mesin.") -ForegroundColor Green
} finally {
    try { [void]$zk.Disconnect() } catch { }
}
