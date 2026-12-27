# HRIS Device Tool

Aplikasi Windows (WinForms, C#) untuk mengelola mesin absensi berbasis ZKTeco (zkemkeeper) yang dipakai HRIS.
Versi kode: 0.9.26.

## Bagian aplikasi
| Bagian | Fungsi |
|---|---|
| Karyawan | Daftar karyawan gabungan dari mesin dan HRIS, master user dan jari |
| Department | Banding dan kirim department |
| Distribusi | Pembagian karyawan per mesin, rencana kirim, hapus |
| Log absensi | Tarik log, impor CSV, kirim ke HRIS, laporan |
| Daftar mesin, Info mesin, User, Sidik jari | Pengelolaan per mesin |
| Pengaturan, Bantuan | Koneksi HRIS, penyimpanan, diagnostik |

## Prasyarat PC
- Windows dengan .NET Framework 4
- Komponen `zkemkeeper.dll` (32-bit) terdaftar di PC. Cek lewat Bantuan > Diagnostik
- Jaringan ke mesin (LAN atau VPN), biasanya port 4370

## Build (tanpa Visual Studio)
Tutup aplikasi lebih dulu (exe yang sedang berjalan membuat build gagal), lalu dari folder ini:

    powershell -ExecutionPolicy Bypass -File .\build.ps1

Hasil: `bin\HrisDeviceTool.exe`. Kompilasi memakai `csc` .NET 4.0 (maksimal C# 5), x86.

## Data dan portabel
Data ada di folder `data\` di samping exe (database SQLite, tarikan, cadangan). Untuk pindah PC, salin seluruh folder.
Comm Key dan token HRIS yang disimpan dienkripsi Windows dan hanya terbaca di PC tempat disimpan; di PC lain isi ulang.

## Keamanan
- Folder `data\` berisi alamat mesin dan template sidik jari (data biometrik). Jangan dimasukkan ke Git.
- `.gitignore` mengecualikannya, dan `build.ps1` menolak build bila berkas data atau hasil build terdaftar di Git.

## Pengembangan
Catatan per tahap ada di [docs/development](../../docs/development/). Uji logika ada di `uji_sqlite\`.
