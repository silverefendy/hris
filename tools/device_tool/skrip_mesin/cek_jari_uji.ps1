if ([IntPtr]::Size -ne 4) { Write-Host "Jalankan dengan PowerShell 32-bit (SysWOW64)."; return }
$ip = Read-Host "IP mesin"
$sec = Read-Host "Comm Key (kosongkan bila tidak ada)" -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
$key = [Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
$id = Read-Host "ID user uji (hanya 999xx)"
$jari = Read-Host "Nomor jari yang dicek (0-9)"
if ($id -notmatch '^999[0-9]{2}$') { Write-Host "DITOLAK: hanya ID uji 99900 sampai 99999."; return }
if ($jari -notmatch '^[0-9]$') { Write-Host "DITOLAK: nomor jari 0 sampai 9."; return }
$fi = [int]$jari

function Hash8([string]$s) {
    $sha = [Security.Cryptography.SHA256]::Create()
    $h = $sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($s))
    return (($h[0..3] | ForEach-Object { $_.ToString("x2") }) -join "")
}

function Sambung {
    $zk = New-Object -ComObject zkemkeeper.ZKEM
    if ($key -ne "" -and [int]$key -ne 0) { $zk.SetCommPassword([int]$key) | Out-Null }
    if (-not $zk.Connect_Net($ip, 4370)) { return $null }
    return $zk
}

function Cobalah([string]$nama, [string[]]$langkah) {
    $zk = Sambung
    if ($zk -eq $null) { Write-Host ("{0}: gagal terhubung" -f $nama); return }
    try {
        foreach ($l in $langkah) {
            if ($l -eq "refresh") { $null = $zk.RefreshData(1) }
            if ($l -eq "readall") { $null = $zk.ReadAllTemplate(1) }
            if ($l -eq "info") { $n = ""; $p = ""; $v = 0; $e = $false; $null = $zk.SSR_GetUserInfo(1, $id, [ref]$n, [ref]$p, [ref]$v, [ref]$e) }
        }
        $f = 0; $t = ""; $len = 0
        $ada = $zk.GetUserTmpExStr(1, $id, $fi, [ref]$f, [ref]$t, [ref]$len)
        Write-Host ("{0,-30} terbaca={1}  flag={2}  panjang={3}  hash={4}" -f $nama, $ada, $f, $t.Length, (Hash8 $t))
    } finally { $zk.Disconnect() }
}

$zk0 = Sambung
if ($zk0 -eq $null) { Write-Host "Gagal terhubung."; return }
try {
    $n0 = ""; $p0 = ""; $v0 = 0; $e0 = $false
    $u0 = $zk0.SSR_GetUserInfo(1, $id, [ref]$n0, [ref]$p0, [ref]$v0, [ref]$e0)
    $c0 = 0; $null = $zk0.GetDeviceStatus(1, 2, [ref]$c0)
    Write-Host ("User {0}: ada={1}, jumlah user di mesin={2}" -f $id, $u0, $c0)
} finally { $zk0.Disconnect() }

Write-Host ("Jari {0}, tiap baris memakai sambungan baru:" -f $fi)
Cobalah "V1 langsung" @()
Cobalah "V2 refresh" @("refresh")
Cobalah "V3 readall (cara aplikasi)" @("readall")
Cobalah "V4 info" @("info")
Cobalah "V5 readall lalu info" @("readall", "info")

Write-Host "Semua jari 0-9 setelah readall:"
$zk = Sambung
if ($zk -eq $null) { Write-Host "Gagal terhubung."; return }
try {
    $null = $zk.ReadAllTemplate(1)
    $ditemukan = 0
    for ($j = 0; $j -le 9; $j++) {
        $f = 0; $t = ""; $len = 0
        $ada = $zk.GetUserTmpExStr(1, $id, $j, [ref]$f, [ref]$t, [ref]$len)
        if ($ada) { $ditemukan++; Write-Host ("  jari {0}: flag={1}  panjang={2}  hash={3}" -f $j, $f, $t.Length, (Hash8 $t)) }
    }
    if ($ditemukan -eq 0) { Write-Host "  tidak ada jari yang terbaca untuk ID ini." }
} finally { $zk.Disconnect() }
