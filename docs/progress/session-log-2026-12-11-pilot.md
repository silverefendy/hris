# Catatan Sesi 11 Desember 2026 (sore): pilot kirim karyawan asli

Disusun: 11 Desember 2026, 17:45 WIB. Pendamping: [session-log-2026-12-11.md](session-log-2026-12-11.md) (verifikasi K1 dan K2), rancangan [../development/pilot-kirim-karyawan-asli.md](../development/pilot-kirim-karyawan-asli.md), ringkasan [status.md](status.md).

Semua klaim "terbukti" berasal dari keluaran yang ditempel pengguna. Nama dan alamat mesin tidak dicantumkan. "Mesin pilot" = satu mesin kecil (sekitar 66 user). "ID pilot" = ID milik pengguna sendiri.

## 1. Hasil

| Hal | Hasil |
|---|---|
| Persiapan | Konflik privilege ID pilot diselesaikan di Master user (status dikonfirmasi). Tiga jari ditulis ke master (baca balik cocok). Aturan Penempatan orang ke mesin pilot dibuat. Rencana kirim diekspor |
| Hapus ID pilot di mesin pilot | Manual lewat menu mesin, karena layar hapus hanya menerima ID uji 999xx (disengaja) |
| Kirim dua kali dari aplikasi (sebelum tambalan) | Hasil identik: dialog melaporkan gagal sebagian (ketiga jari "ditulis", tetapi baca ulang dilaporkan hanya satu jari) |
| Bacaan skrip di luar aplikasi (sambungan baru, urutan ReadAllUserID lalu ReadAllTemplate) | Mesin pilot **memegang user dan ketiga jari**, panjang sama dengan master dan mesin lain. Satu jari diuji hash: sama dengan mesin sumber |
| Privilege di mesin pilot | **0** (User biasa), bukan Super admin seperti di mesin lain |
| Tambalan `Verifikasi`: `ReadAllUserID` sebelum `ReadAllTemplate` | Terpasang (commit `a628d99`). Uji logika 16 dari 16 lulus |
| Kirim ulang ID pilot setelah tambalan (mesin dihapus manual dulu) | **Sukses**, dilaporkan pengguna |

Kesimpulan: penulisan oleh aplikasi sudah benar sejak awal. Yang keliru adalah laporan verifikasi, dan penyebabnya terbukti pada satu kasus: dua kali gagal sebelum tambalan, Sukses sesudahnya, dengan data dan mesin yang sama. Belum diuji pada mesin dan model lain.

## 2. Temuan teknis

| Temuan | Status |
|---|---|
| Privilege selalu 0 karena kode mengirim nilai tetap 0 (`SSR_SetUserInfo(..., 0, true)`). Master memuat privilege, tetapi tidak sampai ke mesin | Terbukti dari kode dan bacaan mesin |
| Bacaan tanpa `ReadAllUserID` sebelum `ReadAllTemplate` gagal membaca jari, baik di skrip uji maupun di `Verifikasi` | Terbukti (skrip: dua mesin; aplikasi: sebelum dan sesudah tambalan) |
| Dugaan "mesin menolak diam-diam" atau "duplikat template" | Gugur |
| Uji `jalankan_kirim_tulis.ps1` tertinggal sejak `2c0185f` (tidak menyertakan `CocokJari.cs`) | Diperbaiki (`31ef48c`) |

## 3. Temuan konflik nama master

| Temuan | Status |
|---|---|
| Konflik nama dihitung tanpa membedakan huruf besar atau kecil. Perbedaan kapital saja bukan konflik | Terbukti dari kode |
| Penyelesaian konflik hanya mengubah `user_master` (nama, privilege, status). Snapshot, tab Karyawan, dan mesin tidak ikut berubah | Terbukti (log perubahan master dan bacaan snapshot) |
| Aplikasi belum bisa memperbarui nama user yang sudah ada di mesin (user yang sudah ada dilewati) | Terbukti dari kode |
| Dari 18 konflik tersisa: sebagian besar ejaan atau singkatan yang bisa diselaraskan dengan nama HRIS; beberapa kemungkinan orang berbeda pada ID yang sama; satu berbeda privilege; dua tidak ada di HRIS | Dari data snapshot dan HRIS |
| Varian nama terbanyak di mesin bisa salah. Di beberapa ID, hanya satu mesin yang sama dengan HRIS | Dari data |
| Nama di mesin tampak dibatasi sekitar 24 karakter (nama terpanjang di data persis 24) | **Dugaan, belum terbukti** |

Rantai yang diusulkan untuk satu data: HRIS (nama resmi) lalu master (nama untuk mesin) lalu mesin.

## 4. Belum terbukti

- Jari kiriman aplikasi dikenali fisik untuk ID pilot (pengguna tidak di lokasi).
- `SSR_SetUserInfo` pada user yang sudah punya jari tidak mengubah jarinya.
- Batas panjang nama di mesin.
- Tambalan bekerja pada model mesin lain.

## 5. Keadaan akhir

| Hal | Keadaan |
|---|---|
| Mesin pilot | ID pilot ada dengan tiga jari. Privilege 0 (hak admin belum dipulihkan) |
| Database lokal | Master ID pilot dikonfirmasi. Empat ID lain diselesaikan konfliknya. Delapan belas konflik tersisa |
| Karyawan lain | Belum dikirim |

## 6. Langkah berikutnya

1. Dialog Selesaikan konflik menampilkan nama HRIS sebagai pilihan (hanya database lokal).
2. Selesaikan konflik yang ejaannya jelas dengan nama HRIS. Yang kemungkinan orang berbeda ditanyakan ke HRD.
3. Uji ID uji: ubah nama user yang sudah ada, jari harus tetap utuh.
4. Fitur perbarui nama di mesin, lalu tarik ulang snapshot.
5. Opsi privilege dari master (kotak centang bawaan mati, administrator saja).
6. Di lokasi: pulihkan privilege ID pilot, tap fisik ketiga jari.
