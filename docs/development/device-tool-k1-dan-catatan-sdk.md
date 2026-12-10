# Device Tool: K1, Tab Penempatan, dan Catatan SDK

Diperbarui: 10 Desember 2026. Berlaku untuk Device Tool 0.9.x (`tools/device_tool`).

Dokumen ini mencatat apa yang sudah terbukti, apa yang masih dugaan, dan aturan uji untuk jalur kirim user dan jari ke mesin (K1). Alamat dan nama mesin sengaja tidak dicantumkan.

## 1. Ringkasan

| Hal | Status |
|---|---|
| K1: kirim user dan jari ke satu mesin | Berjalan. User dibuat dan jari ditulis. Isi di mesin identik dengan master (terbukti lewat Ambil sidik jari pada lima mesin) |
| Verifikasi akhir jari | Sebelum perbaikan, melaporkan "Gagal" padahal isi benar. Penyebab sudah ditemukan (bagian 3). Perbaikan sudah terpasang di PC pengembang, **belum dibuktikan di mesin** |
| Bukti jari dikenali secara fisik | Jari yang ditulis dengan bentuk lama (1272) terbukti dikenali. Jari yang ditulis lewat jalur 1264 **belum** dibuktikan |
| Tab Penempatan | Sudah menjadi tab utama. Layar yang menulis ke mesin tetap dialog |
| Wajah | Dilewatkan (bagian 5) |
| Hapus user atau jari | Aplikasi tidak punya fungsi hapus. Uji hapus ID uji lewat skrip terpisah (bagian 6) |

## 2. Dua bentuk bacaan template jari

SDK mengembalikan template jari yang sama dalam dua bentuk, tergantung keadaan pembacaan. Contoh satu jari milik ID uji:

| Cara baca | Panjang | Hash (SHA-256 UTF-8, 8 heks pertama) |
|---|---|---|
| Langsung setelah `RefreshData` | 1272 | `ab42d227` |
| Setelah `ReadAllTemplate` | 1264 | `130ce13d` (sama dengan master di database) |

Catatan:
- Kedua bentuk **tidak saling diawali** (bukan potongan atau tambahan di ujung).
- Bacaan langsung seluruhnya karakter base64. Tidak ada NUL atau spasi di ujung.
- Master di database berasal dari jalur baca massal (`BacaSemuaTemplate`), yaitu bentuk setelah `ReadAllTemplate`.

## 3. Urutan baca yang benar

Uji baca-saja pada satu mesin (ID uji, jari yang sama), setiap urutan dimulai dari sambungan baru:

| Urutan | Panjang |
|---|---|
| `RefreshData`, baca | 1272 |
| `RefreshData`, `ReadAllTemplate`, `SSR_GetUserInfo`, baca | **1272** |
| `ReadAllTemplate`, baca | **1264** |
| lalu `SSR_GetUserInfo`, baca lagi | 1264 |

Kesimpulan yang terbukti:
1. `ReadAllTemplate` saja sudah cukup. `ReadAllUserID` tidak diperlukan.
2. `SSR_GetUserInfo` yang dipanggil **sebelum pembacaan jari pertama** setelah `ReadAllTemplate` mengembalikan bacaan ke bentuk 1272. Setelah satu pembacaan jari, panggilan itu tidak mengganggu lagi.

Aturan urutan untuk `KirimMesinTulis.Verifikasi`:

`RefreshData` -> `ReadAllTemplate` (sekali) -> baca jari -> baru `SSR_GetUserInfo`.

Perbaikan: pemanggilan `SSR_GetUserInfo` dipindah ke setelah loop jari. Uji tulis dengan mesin tiruan lulus 16 dari 16, tetapi uji itu tidak menjangkau perilaku SDK. Pembuktian sebenarnya: kirim ID uji baru ke satu mesin dan lihat hasil "diverifikasi dengan sambungan baru".

Dugaan yang sudah gugur:
- Ekor nol (`AAAAAAAA`) pada bacaan langsung. Komentar dan fungsi `EkorNol` di `KirimMesinTulis.cs` keliru dan boleh dihapus pada pembersihan berikutnya.
- Sisa karakter kosong yang dipangkas `Trim`.
- `ReadAllTemplate` dipanggil sekali di awal tanpa memperhatikan urutan.
- `ReadAllUserID` diperlukan.

## 4. Tab Penempatan

| Hal | Keputusan |
|---|---|
| Cara | `PenempatanForm` ditanam di halaman tab (`TopLevel = false`, mengisi halaman) lewat `Tanam(induk)`. Layar dimuat saat tab pertama dipilih dan dimuat ulang tiap kali dipilih lagi (`MuatUlang()`) |
| Hak akses | `Peran.Boleh` menampilkan pesan dan mencatat "Ditolak" bila peran kurang, sehingga dipanggil saat tab **dipilih**, bukan saat membangun tab. Bila ditolak, kembali ke tab Karyawan |
| Tombol "Penempatan..." di Karyawan | Tetap ada sebagai jalan kembali (dialog lama) |
| Tetap dialog | Layar kirim ke mesin (menulis ke mesin, modal sebagai pengaman), login, konfirmasi, progres |
| Tahap berikutnya | Master user dan Lihat database, satu per sesi, setelah Penempatan terbukti stabil |

Pemeriksaan isi tab secara lengkap (tambah aturan, pindah tab dan kembali, tema) belum dilaporkan pada saat dokumen ini ditulis.

## 5. Wajah

| Hal | Kondisi |
|---|---|
| Versi algoritma wajah antar mesin | Berbeda: 35, 7, dan 40 pada mesin yang berlainan. Setahu penulis, template wajah beda versi tidak saling kompatibel (belum diverifikasi) |
| Baca wajah (`GetUserFaceStr`, indeks 0 sampai 60) | Gagal pada dua mesin (versi 35 dan 7). `GetLastError` -4993, artinya belum diketahui |
| Kekuatan bukti | Uji pada mesin versi 7 **tidak konklusif**: ID yang dibaca belum tentu memiliki wajah di mesin itu |
| Keputusan 10 Des 2026 | Wajah dilewatkan. Bila perlu, wajah didaftarkan langsung di mesin absensi |
| Catatan hukum | Wajah dan sidik jari adalah data biometrik. Dasar hukum dan kewajiban (UU Pelindungan Data Pribadi) perlu dikonfirmasi ke sumber resmi atau konsultan hukum sebelum biometrik disimpan di aplikasi |

Bila dibuka lagi: daftarkan wajah untuk ID uji di mesin versi 7 lewat menu mesin, lalu baca dengan dua cara (langsung dan setelah `ReadAllTemplate`).

## 6. Hapus user atau jari

Aplikasi sengaja tidak memiliki fungsi hapus. Uji `T10` memastikan kode sumber tidak memuat fungsi penghapus atau reset.

Hasil uji hapus satu ID uji (`999xx`) lewat skrip terpisah di luar aplikasi, satu mesin:

| Hal | Hasil |
|---|---|
| `SSR_DeleteEnrollData(1, id, 12)` | Mengembalikan `True`, `GetLastError` 1 |
| Jumlah user di mesin | Turun satu (66 menjadi 65) |
| `SSR_GetUserInfo` sesudah hapus | Masih `True`. Penyebabnya belum diketahui, jadi pemeriksaan keberadaan user lewat fungsi itu belum dapat dipercaya. Periksa ulang dengan Cek user atau daftar user |

Rancangan pengaman fitur hapus di aplikasi (belum dibuat, perlu persetujuan):

| No | Pengaman |
|---|---|
| 1 | Cadangan template di database wajib ada sebelum hapus |
| 2 | Daftar eksplisit (kotak centang), tidak ada "hapus semua kecuali" |
| 3 | Pratinjau: ID, nama, mesin, jumlah jari. Belum ada yang terhapus |
| 4 | Konfirmasi ganda: ringkasan, lalu ketik jumlah dan nama mesin |
| 5 | Batas jumlah per klik (nilai ditentukan pemilik, usulan 50), satu mesin |
| 6 | Hanya peran administrator |
| 7 | Verifikasi: baca ulang setelah hapus |
| 8 | Semua penghapusan tercatat di log aktivitas |
| 9 | Fungsi hapus di berkas tersendiri. Uji `T10` diubah agar hanya berkas itu yang boleh memuatnya |

Pilihan banyak ID (misalnya per department) diinginkan. Pemilihan lewat tampilan Karyawan dengan penyaring department (belum ada).

## 7. Aturan uji menulis ke mesin

- Hanya ID uji berawalan `999`.
- Satu mesin, batas satu user per klik, jam sepi.
- Layar kirim mesin yang belum diuji lintas model tidak dibuka.
- Jangan menampilkan isi template jari. Cukup panjang dan hash.
- Jangan menempel Comm Key atau sandi ke obrolan atau dokumen.
- Setiap PC memiliki database terpisah. Uji yang membutuhkan master jari dijalankan di PC yang memegangnya, setelah `git pull` dan build.

## 8. Skrip uji baca-saja

Skrip PowerShell 32-bit (COM `zkemkeeper.ZKEM`) untuk membedah bacaan jari, menguji urutan baca, membaca wajah, dan menghapus ID uji ditulis sebagai berkas sementara di PC pengembang. Skrip meminta alamat mesin dan Comm Key saat dijalankan dan tidak disimpan di repo.

## 9. Rujukan

- [device-tool-0.9.x-penempatan.md](device-tool-0.9.x-penempatan.md)
- [device-tool-0.9.x-master-user.md](device-tool-0.9.x-master-user.md)
- [device-tool-peran-dan-comm-key.md](device-tool-peran-dan-comm-key.md)
- [../progress/session-log-2026-12-10.md](../progress/session-log-2026-12-10.md)
