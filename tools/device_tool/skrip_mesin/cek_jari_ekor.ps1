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

$zk = New-Object -ComObject zkemkeeper.ZKEM
if ($key -ne "" -and [int]$key -ne 0) { $zk.SetCommPassword([int]$key) | Out-Null }
if (-not $zk.Connect_Net($ip, 4370)) { Write-Host "Gagal terhubung."; return }
try {
    $n = ""; $p = ""; $v = 0; $e = $false
    $ada = $zk.SSR_GetUserInfo(1, $id, [ref]$n, [ref]$p, [ref]$v, [ref]$e)
    Write-Host ("User {0}: ada={1}" -f $id, $ada)
    if (-not $ada) { return }
    $f = 0; $t = ""; $len = 0
    $ok = $zk.GetUserTmpExStr(1, $id, $fi, [ref]$f, [ref]$t, [ref]$len)
    if (-not $ok) { Write-Host "Jari tidak terbaca."; return }
    $L = $t.Length
    Write-Host ("Terbaca: flag={0}  panjang={1}  hash penuh={2}" -f $f, $L, (Hash8 $t))
    if ($L -gt 8) {
        $awal = $t.Substring(0, $L - 8)
        $ekor = $t.Substring($L - 8)
        Write-Host ("Tanpa 8 karakter terakhir: panjang={0}  hash={1}" -f $awal.Length, (Hash8 $awal))
        Write-Host ("8 karakter terakhir persis AAAAAAAA: {0}" -f ($ekor -ceq "AAAAAAAA"))
    }
} finally { $zk.Disconnect() }
