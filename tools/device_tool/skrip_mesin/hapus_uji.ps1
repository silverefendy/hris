if ([IntPtr]::Size -ne 4) { Write-Host "Jalankan dengan PowerShell 32-bit (SysWOW64)."; return }
$zk = New-Object -ComObject zkemkeeper.ZKEM
$ip = Read-Host "IP mesin"
$sec = Read-Host "Comm Key (kosongkan bila tidak ada)" -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
$key = [Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
$id = Read-Host "ID user uji yang dihapus (hanya 999xx)"
if ($id -notmatch '^999\d{2}$') { Write-Host "DITOLAK: skrip ini hanya untuk ID uji 99900 sampai 99999."; return }

if ($key -ne "" -and [int]$key -ne 0) { $zk.SetCommPassword([int]$key) | Out-Null }
if (-not $zk.Connect_Net($ip, 4370)) { Write-Host "Gagal terhubung."; return }
try {
    $nama = ""; $pw = ""; $priv = 0; $en = $false
    $ada = $zk.SSR_GetUserInfo(1, $id, [ref]$nama, [ref]$pw, [ref]$priv, [ref]$en)
    $n = 0; $null = $zk.GetDeviceStatus(1, 2, [ref]$n)
    Write-Host ("Sebelum : user ada={0}, nama='{1}', jumlah user di mesin={2}" -f $ada, $nama, $n)
    if (-not $ada) { Write-Host "User tidak ada di mesin ini. Tidak ada yang dilakukan."; return }

    $konf = Read-Host ("Ketik persis  HAPUS {0}  untuk menghapus user ini dari mesin ini" -f $id)
    if ($konf -ne ("HAPUS " + $id)) { Write-Host "Dibatalkan."; return }

    $null = $zk.EnableDevice(1, $false)
    $hasil = $zk.SSR_DeleteEnrollData(1, $id, 12)
    $e = 0; $null = $zk.GetLastError([ref]$e)
    Write-Host ("SSR_DeleteEnrollData(1, {0}, 12) = {1}, GetLastError={2}" -f $id, $hasil, $e)

    $null = $zk.RefreshData(1)
    $nama2 = ""; $pw2 = ""; $priv2 = 0; $en2 = $false
    $ada2 = $zk.SSR_GetUserInfo(1, $id, [ref]$nama2, [ref]$pw2, [ref]$priv2, [ref]$en2)
    $n2 = 0; $null = $zk.GetDeviceStatus(1, 2, [ref]$n2)
    Write-Host ("Sesudah (sambungan sama, TIDAK dapat dipercaya): ada={0}, jumlah={1}" -f $ada2, $n2)
} finally {
    try { $null = $zk.EnableDevice(1, $true) } catch { }
    $zk.Disconnect()
    if ($null -ne $hasil) {
        Start-Sleep -Seconds 1
        $zk2 = New-Object -ComObject zkemkeeper.ZKEM
        if ($key -ne "" -and [int]$key -ne 0) { $zk2.SetCommPassword([int]$key) | Out-Null }
        if ($zk2.Connect_Net($ip, 4370)) {
            try {
                $x1 = ""; $x2 = ""; $x3 = 0; $x4 = $false
                $ada3 = $zk2.SSR_GetUserInfo(1, $id, [ref]$x1, [ref]$x2, [ref]$x3, [ref]$x4)
                $n3 = 0; $null = $zk2.GetDeviceStatus(1, 2, [ref]$n3)
                Write-Host ("Sambungan baru (BUKTI): user ada={0}, jumlah user di mesin={1}" -f $ada3, $n3)
            } finally { $zk2.Disconnect() }
        } else { Write-Host "Sambungan baru gagal. Jalankan skrip ini sekali lagi untuk bukti." }
    }
}
