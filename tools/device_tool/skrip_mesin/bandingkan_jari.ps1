$id = Read-Host "ID user uji (hanya 999xx)"
if ($id -notmatch '^999\d\d$') { Write-Host "GAGAL: hanya ID 999xx."; return }
$ip = Read-Host "IP mesin"
$kunci = Read-Host "Comm Key (kosongkan bila tidak ada)"
$jari = [int](Read-Host "Nomor jari (0-9)")
$master = "130ce13d"

function Hash8([string]$s) {
    $sha = [Security.Cryptography.SHA256]::Create()
    $h = $sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($s))
    return (($h | ForEach-Object { $_.ToString("x2") }) -join "").Substring(0,8)
}

Write-Host ("Uji hash string kosong (harus e3b0c442): {0}" -f (Hash8 ""))

$zk = New-Object -ComObject "zkemkeeper.ZKEM"
if ($kunci -ne "") { $zk.SetCommPassword([int]$kunci) | Out-Null }
if (-not $zk.Connect_Net($ip, 4370)) { Write-Host "GAGAL: tidak bisa terhubung."; return }
try {
    $n = ""; $pw = ""; $pv = 0; $en = $false
    $ada = $zk.SSR_GetUserInfo(1, $id, [ref]$n, [ref]$pw, [ref]$pv, [ref]$en)
    Write-Host ("User {0}: ada={1}" -f $id, $ada)

    $flag = 0; $tmp = ""; $len = 0
    $okA = $zk.GetUserTmpExStr(1, $id, $jari, [ref]$flag, [ref]$tmp, [ref]$len)
    $A = [string]$tmp
    Write-Host ("API A GetUserTmpExStr: ok={0} panjang={1} hash={2}" -f $okA, $A.Length, (Hash8 $A))

    $tmp2 = ""; $len2 = 0
    $B = ""
    try {
        $okB = $zk.SSR_GetUserTmpStr(1, $id, $jari, [ref]$tmp2, [ref]$len2)
        $B = [string]$tmp2
        Write-Host ("API B SSR_GetUserTmpStr: ok={0} panjang={1} hash={2}" -f $okB, $B.Length, (Hash8 $B))
    } catch { Write-Host ("API B tidak tersedia: {0}" -f $_.Exception.Message) }

    if ($A.Length -gt 8) {
        $ditemukan = $false
        for ($p = 0; $p -le $A.Length - 8; $p++) {
            $kandidat = $A.Remove($p, 8)
            if ((Hash8 $kandidat) -eq $master) {
                $ditemukan = $true
                Write-Host ("COCOK MASTER: membuang 8 karakter di posisi {0} (sisa bagi 4 = {1})" -f $p, ($p % 4))
                if ($p % 4 -eq 0) {
                    $blok = [Convert]::FromBase64String($A.Substring($p, 8))
                    Write-Host ("Byte blok yang dibuang: {0}" -f ($blok -join ","))
                }
            }
        }
        if (-not $ditemukan) { Write-Host "TIDAK ADA blok 8 karakter yang bila dibuang menghasilkan master." }
    }
    if ($B.Length -gt 0) {
        Write-Host ("API B sama dengan master: {0}" -f ((Hash8 $B) -eq $master))
        Write-Host ("API A sama dengan API B: {0}" -f ($A -ceq $B))
    }
} finally { $zk.Disconnect() }
