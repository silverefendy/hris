# Device Tool 0.9.1 sampai Master User (M5b)

Diperbarui: 4 Desember 2026

Melengkapi [device-tool-0.9.0-tahap-a.md](device-tool-0.9.0-tahap-a.md). Aplikasi Windows (C#) di `tools/device_tool`; database lokal SQLite (`hdt.sqlite`). Disusun dari catatan sesi, belum diverifikasi ulang terhadap kode.

## 1. Versi dan isi

| Versi | Isi | Skema |
|---|---|---|
| 0.9.1 | Tarikan masuk ke database lokal, Impor CSV | v4: `log_absensi`, `tarikan_log` |
| 0.9.2 | Layar lihat log: Rincian, Rekap, Status mesin | |
| 0.9.3 | Tarik banyak mesin sekaligus (semua log atau rentang tanggal), durasi tarikan | |
| tahap F (sampai 0.9.7) | Salin shift dari HRIS, laporan harian, salin karyawan dan Department dari HRIS | v5 sampai v6 |
| 0.9.8 | Pola shift (`pola_shift`, `jadwal_karyawan`, `salin_pola`) | v7 |
| 0.9.9 | Kotak "Sembunyikan belum ada tap" di tab Harian | |
| 0.9.10, 0.9.11 | Nomor baris di tabel dan ListView | |
| 0.9.12, 0.9.13 | Pembaca pola di laporan harian; filter department dan grup di Harian | |
| Master user M3a sampai M5b | `user_master`, `template_master`, `master_log`, layar Master user, karyawan baru | v8 sampai v10 |

Database yang lebih baru ditolak aplikasi lama. Cadangan otomatis `hdt_sebelum_v*` dibuat saat naik skema.

## 2. Master user

| Tahap | Isi |
|---|---|
| M3a | Skema v8 (`user_master`, `template_master`) |
| M3b-1 | Dry-run `MasterUser.Hitung` dari `user_mesin`; tulis `user_master` lewat `tulis_master.ps1` (pratinjau bawaan, tulis hanya dengan `-Tulis`, ulang tidak menimpa status manual, nonaktif, atau dikonfirmasi) |
| M4a | Layar Master user (lihat, filter, ekspor CSV tanpa nomor kartu); skema v9 `master_log` |
| M4b | Ubah nama, selesaikan konflik, nonaktifkan, aktifkan; semua perubahan tercatat di `master_log` |
| M5a | Dialog karyawan baru; skema v10 (kolom `no_induk`, `department`); nomor otomatis = terbesar angka di bawah 99000 dari `user_master`, `user_mesin`, `karyawan_hris` ditambah 1, minimal 10001 |
| M5b | Nomor juga diminta dari server (`get_id_finger_berikutnya`); nilai terbesar dipakai |

Aturan:
- ID karyawan sama dengan ID mesin, dan sama di semua mesin.
- Privilege berbeda antar mesin: dipakai yang mayoritas (seri = terendah), status tetap konflik. Privilege mesin: 0 User, 1 Enroller, 2 Admin, 3 Super admin (bukan peran login aplikasi).
- Nama kosong diisi dari HRIS bila `id_finger` cocok satu dokumen; nama kosong tanpa HRIS tetap siap.
- Konflik nama diklasifikasi: beda tanda baca = siap; typo atau mirip = konflik ringan; beda total = ditinjau HRD.
- ID uji (99000 ke atas) dan ID bukan angka tidak ditulis; template jari tidak ikut (M3b-2).
- ID yang hilang dari mesin tidak dihapus dari master.

Hasil dry-run dan tulis di PC kantor (1 Des 2026): `user_mesin` 3.607 baris; calon master 1.918 (siap 1.895, konflik 23: nama 21, privilege 2); `user_master` terisi 1.918.

## 3. Peran dan keamanan

- Hak per aksi di `Peran.cs`; ubah master di level manager, konfirmasi privilege di atas 0 di level administrator.
- Aplikasi tidak pernah menghapus data di mesin. Fungsi SDK penghapus (misalnya `ClearData`, `DeleteUserPhoto`, `DelUserFace`) tidak dipanggil. Belum ada fitur tulis ke mesin.
- Template jari: keputusan menyimpan hanya versi terbaru dan terenkripsi; implementasi dan dasar hukum biometrik (UU PDP) belum diverifikasi.
- Token ke server lewat header `X-HRIS-Token` (endpoint karyawan, Department, pola shift, jadwal shift, nomor ID).

## 4. Belum dikerjakan

| Tahap | Isi |
|---|---|
| M5c | Sinkron karyawan baru ke HRIS (butuh endpoint tulis dan persetujuan) |
| M3b-2 | Template master (`template_jari` kantor 9.419 baris) |
| M6 | Tulis ke satu mesin uji (ID 999xx, persetujuan terpisah) |
| M7, M8 | Distribusi per department; foto atau face ID |
| Sisa | Push M5b, pull dan build di PC kantor, kata sandi bawaan akun aplikasi, `UjiTemplate.exe` gagal -307, aturan awalan No Induk, 9 konflik nama untuk ditinjau HRD |
