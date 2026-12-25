# Serah Terima Proyek HRIS (25 Desember 2026, WIB)

Dibaca pertama kali oleh sesi Claude berikutnya.

## 1. Proyek

| Hal | Isi |
|---|---|
| Repo | github.com/silverefendy/hris, branch `main` |
| Server | Custom app `hris`, Frappe/ERPNext v16, berdampingan dengan HRMS |
| Desktop | HRIS Device Tool (C# WinForms), folder `tools/device_tool` |
| Commit terakhir | `08d5156` (Device Tool 0.9.24) |
| Panduan repo | `CLAUDE.md`, `docs/progress/`, `docs/decisions/` |

## 2. Aturan kerja

- Bahasa Indonesia, istilah teknis Inggris, jawaban terstruktur, ada timestamp WIB.
- Claude hanya push file `.md`, dan hanya bila diminta "push". Kode diberikan sebagai skrip yang dijalankan Efendy (server: bash heredoc; Device Tool: PowerShell).
- Jangan ubah core ERPNext/HRMS. Jelaskan risiko dan minta konfirmasi sebelum mengubah DocType yang sudah berjalan.
- Jangan menulis IP, nama mesin, kata sandi, atau data karyawan ke dokumen.
- Jangan klaim berhasil sebelum ada hasil uji. Satu pertanyaan klarifikasi per jawaban.
- Tulis ke mesin absensi atau database hanya dengan persetujuan eksplisit.

## 3. Cara kerja teknis Device Tool

- Build: `tools\device_tool\build.ps1` (csc .NET 4.0, **maksimal C# 5**, x86).
- Pola perubahan: skrip `hdt_XXXX.ps1` berisi diff, lalu `git pull`, `git apply --check`, `git apply`, build.
- Claude bisa uji kompilasi dengan Mono (`mcs`). Tampilan dan perilaku tetap harus diuji di Windows.
- Skrip uji di `uji_sqlite` hanya mengompilasi sebagian file. Cek dampaknya bila menambah ketergantungan antar file.
- Data lokal: folder `data` di sebelah exe (`db`, `tarikan`, `retensi.txt`).
- Peran: aksi didaftarkan di `Peran.cs`; yang tidak terdaftar menjadi khusus administrator.

## 4. Selesai pada 23-25 Desember

| Versi | Isi | Status |
|---|---|---|
| 0.9.20 | Menu samping | Commit |
| 0.9.22 | Toolbar ringkas (termasuk 0.9.21), istilah Pull/Push, aturan hapus untuk ID yang hanya ada di mesin, daftar user dilewati, Rencana Push | Uji GUI dan hapus berhasil |
| 0.9.23 | Arsipkan, kembalikan, hapus permanen karyawan | Commit, uji belum dilaporkan |
| 0.9.24 | Settings > Penyimpanan, pembersihan CSV dan cadangan database, tombol Backup jari | Commit, uji belum dilaporkan |

Cadangan sidik jari ke master juga sudah dijalankan lewat skrip pada 24 Desember.

## 5. Belum selesai: Device Tool

### Perlu diuji
1. Arsipkan, kembalikan, hapus permanen satu ID uji, lalu Pull user (ID harus muncul lagi).
2. Settings > Penyimpanan: Save, buka ulang, nilai tetap. Pembersihan baru aktif setelah Save.
3. Backup jari dari aplikasi.
4. Kelola salinan: isi tempat sampah, dan Pulihkan tidak dipindahkan lagi.

### Perlu dikerjakan
1. Merapikan jendela **Master user** dan **Kelola salinan** (minta screenshot dulu).
2. Layar pilih manual jari yang berbeda antar mesin (5 pada hitungan terakhir).
3. Tinjau 80 baris yang dilewati Backup jari (master konflik atau nonaktif).
4. K3 (perbarui nama di mesin) secara massal.
5. Uji kirim karyawan asli (`pilot-kirim-karyawan-asli.md`) dan uji lintas model mesin.
6. Penyesuaian uji `T10`, karena aplikasi sekarang punya fitur hapus.
7. Aplikasi belum mengirim privilege dari master (selalu User). Belum diputuskan.
8. Wajah: ditunda, didaftarkan langsung di mesin.

### Perlu dipastikan (catatan lama)
- ID uji di mesin sudah dibersihkan atau belum.
- Hak admin dan jari operator yang dipakai uji pilot sudah dipulihkan atau belum.

## 6. Belum selesai: HRIS server

Sumber: `docs/progress/status.md` (diperbarui 13 Desember) dan catatan sesi. Cek ulang sebelum dikerjakan.

| Prioritas | Pekerjaan | Penanggung jawab |
|---|---|---|
| Mendesak | Cuti bersama: model belum diputuskan, tenggat 24 Desember sudah lewat | Efendy, HRD |
| Tinggi | Data gaji per karyawan (Employee Pay) masih 0, butuh templat dari HRD | HRD |
| Tinggi | Uji asap dan uji per peran di produksi | IT |
| Sedang | Uji realtime di browser | IT |
| Sedang | Hentikan 8 job HRMS berisiko, lalu putuskan aktivasi scheduler | Efendy |
| Sedang | Format slip gaji, berkas transfer bank, laporan HRD standar, jatah cuti sebagai pengaturan | Sesi berikutnya |
| Ditunda | PPh 21 | Efendy, HRD |
| Keputusan | Siapa Payroll Manager, satu atau dua bench, lisensi dan merek, nasib site `test.local` | Efendy, HRD |
| Keamanan | Tinjau akun, kata sandi, dan akses (rincian tidak ditulis di sini) | IT |

## 7. Dokumentasi tertunda

- `status.md` dan session log belum memuat Device Tool 0.9.17 sampai 0.9.24.
- `data-model.md`, `api.md`, nomor K keputusan 4 Desember, kontak di `SECURITY.md`.

## 8. Kalimat pembuka untuk sesi berikutnya

> Baca `CLAUDE.md`, lalu `docs/progress/serah-terima-2026-12-25.md` di repo silverefendy/hris. Lanjutkan dari bagian 5 "Perlu diuji". Saya laporkan hasil ujinya.
