# Catatan Sesi 11 Desember 2026 (sore): pilot kirim karyawan asli

Disusun: 11 Desember 2026, 17:10 WIB. Pendamping: [session-log-2026-12-11.md](session-log-2026-12-11.md) (verifikasi K1 dan K2), rancangan [../development/pilot-kirim-karyawan-asli.md](../development/pilot-kirim-karyawan-asli.md), ringkasan [status.md](status.md).

Semua klaim "terbukti" berasal dari keluaran yang ditempel pengguna. Nama dan alamat mesin tidak dicantumkan. "Mesin pilot" = satu mesin kecil (sekitar 66 user). "ID pilot" = ID milik pengguna sendiri.

## 1. Hasil

| Hal | Hasil |
|---|---|
| Persiapan | Konflik privilege ID pilot diselesaikan di Master user (status dikonfirmasi). Tiga jari ditulis ke master (baca balik cocok). Aturan Penempatan orang ke mesin pilot dibuat. Rencana kirim diekspor |
| Hapus ID pilot di mesin pilot | Manual lewat menu mesin, karena layar hapus hanya menerima ID uji 999xx (disengaja) |
| Kirim dua kali dari aplikasi | Hasil identik: dialog melaporkan gagal sebagian (ketiga jari "ditulis", tetapi baca ulang dilaporkan hanya satu jari) |
| Bacaan skrip di luar aplikasi (sambungan baru, urutan ReadAllUserID lalu ReadAllTemplate) | Mesin pilot **memegang user dan ketiga jari**. Panjang sama dengan master dan mesin lain. Satu jari diuji hash: sama dengan mesin sumber |
| Privilege di mesin pilot | **0** (User biasa), bukan Super admin seperti di mesin lain |
| Menimpa satu jari dengan data identik | Berhasil, baca balik sama (tidak mengubah apa pun) |

Kesimpulan: **penulisan oleh aplikasi berhasil**. Yang keliru adalah **laporan verifikasi** aplikasi. Penyebab pastinya belum terbukti.

## 2. Temuan teknis

| Temuan | Status |
|---|---|
| Privilege selalu 0 karena kode mengirim nilai tetap 0 (`SSR_SetUserInfo(..., 0, true)`). Bawaan aman, tetapi hak admin tidak ikut terpindah | Terbukti dari kode dan bacaan mesin |
| Skrip uji tanpa `ReadAllUserID` sebelum `ReadAllTemplate` gagal membaca jari di dua mesin yang terbukti memegangnya. Dengan urutan lengkap, kedua mesin terbaca | Terbukti untuk skrip PowerShell |
| `Verifikasi` di aplikasi memanggil `ReadAllTemplate` dan `SSR_GetUserInfo` tetapi **tidak** `ReadAllUserID` | Terbukti dari kode. Bahwa ini penyebab laporan keliru: **belum terbukti** |
| Dugaan "mesin menolak diam-diam" atau "duplikat template" | Gugur: tidak ada ID lain dengan template identik, dan jari memang tersimpan |
| Dugaan lain (waktu atau urutan tulis tiga jari) | Gugur sebagai penyebab kehilangan data; masih mungkin memengaruhi bacaan |

## 3. Belum terbukti

- Jari kiriman aplikasi dikenali fisik untuk ID pilot (pengguna tidak di lokasi).
- Perbaikan `Verifikasi` (urutan baca lengkap) menghilangkan laporan keliru.
- Kirim multi-jari kedua kali dengan hasil Sukses.

## 4. Keadaan akhir

| Hal | Keadaan |
|---|---|
| Mesin pilot | ID pilot ada, aktif, privilege 0, tiga jari tersimpan. Hak admin belum dipulihkan |
| Mesin lain | Tidak disentuh (skrip uji hanya membaca, satu jari ditimpa dengan data identik di mesin pilot) |
| Database lokal | Master ID pilot dikonfirmasi, tiga jari. Snapshot mesin pilot usang |
| Karyawan lain | Belum dikirim |

## 5. Langkah berikutnya

1. Tambalan `Verifikasi`: `ReadAllUserID` sebelum `ReadAllTemplate`. Build dan uji logika.
2. Di lokasi: pulihkan privilege lewat admin lain, tap fisik ketiga jari, lalu tarik ulang snapshot (Ambil user, Ambil sidik jari).
3. Uji ulang kirim multi-jari: hapus manual ID pilot di mesin pilot, kirim lewat aplikasi, periksa dengan sambungan baru.
4. Putuskan opsi privilege dari master (kotak centang, bawaan mati, administrator saja).
5. Telusuri jari beda antar mesin (24 pada pratinjau terakhir) dan layar pilihnya.
