# Pilot kirim karyawan asli ke satu mesin (Device Tool)

Status: **PILOT BERJALAN, kirim terbukti Sukses; tap fisik belum diuji** (11 Desember 2026, 17:45 WIB). Rancangan disusun 11 Desember 2026, 13:50 WIB. Hasil pelaksanaan: bagian 8 dan [../progress/session-log-2026-12-11-pilot.md](../progress/session-log-2026-12-11-pilot.md).

Catatan: nama dan IP mesin sengaja tidak dicantumkan (aturan repo). "Mesin pilot" = satu mesin kecil dengan sekitar 65 user yang sudah pernah dipakai uji dan bersih dari ID 99901. Nama aslinya dicatat di luar repo.

## 1. Tujuan

Membuktikan bahwa alur kirim yang sudah lulus untuk ID uji (99901) juga bekerja untuk
karyawan asli, pada skala sangat kecil, sebelum dipakai lebih luas.

Bukan tujuan pilot ini: mengisi seluruh mesin, mengubah aturan Penempatan secara luas,
atau menyentuh mesin tipe SDK terpisah (agen Windows).

## 2. Dasar (sudah terbukti per 11 Des 2026)

| Bukti | Keterangan |
|---|---|
| Kirim user + jari 99901 ke mesin uji showroom | Sukses 1, verifikasi sambungan baru menerima bentuk 1272 (`CocokJari`) |
| Jari kiriman aplikasi dikenali fisik | Tap berhasil setelah kirim (sebelumnya, tanpa user di mesin, tap gagal) |
| Hapus lewat menu K2 | Terhapus dan terverifikasi; catatan aktivitas lengkap; mesin aktif kembali |

Batas bukti: satu user, satu jari, satu mesin. Jari user asli (template dari master) belum diuji.

## 3. Keputusan yang diusulkan (perlu disetujui Efendy)

| No | Keputusan | Usulan | Alasan |
|---|---|---|---|
| 1 | Mesin pilot | Mesin kecil (sekitar 65 user) | Sudah dipakai uji, bersih dari 99901 |
| 2 | Orang pilot | 1 sampai 3 orang IT yang (a) punya jari tersimpan di master, (b) belum ada di mesin pilot | Bisa langsung tap dan mengecek sendiri. Aplikasi hanya menambah user baru, jadi yang sudah ada di mesin tidak akan muncul |
| 3 | Batas per klik | **3** (bukan 20) | Membatasi dampak bila ada kejutan |
| 4 | Arsip sebelum kirim | "Ekspor mesin ini" untuk mesin pilot | Murah dibuat, bisa jadi pembanding |
| 5 | Waktu | Di luar jam masuk dan pulang | Semua mesin adalah mesin produksi |
| 6 | Cara memasukkan ke Rencana kirim | Aturan Penempatan khusus untuk orang pilot | Alur resmi aplikasi. Bentuk dialog "Tambah aturan" perlu dilihat dulu (lihat bagian 4, langkah 2) |

## 4. Langkah

### A. Persiapan (tidak mengubah mesin)

1. Tab **Karyawan**: pilih calon dengan kolom *Jari tersimpan* lebih dari 0 dan *Ada di mesin* tidak memuat mesin pilot. Catat ID-nya.
2. Tab **Penempatan > Aturan > Tambah aturan...**: buat aturan untuk orang pilot ke mesin pilot. Pakai bentuk pengecualian per orang bila tersedia di dialog. **Isi dialog ini belum dilihat; sesuaikan dan laporkan bila ada pilihan yang tidak jelas.**
3. **Muat ulang**, lalu tab **Pratinjau per orang**: pastikan hanya orang pilot yang terkena aturan ini.

### B. Uji kering (tetap tidak mengubah mesin)

4. Tab **Rencana kirim**: pilih mesin pilot, "Tarik ulang dan hitung". Kolom *Perlu ditambah* harus sama dengan jumlah orang pilot.
5. Buka **Kirim user ke mesin...** untuk mesin pilot, **Tarik ulang dan hitung** (hanya membaca). Daftar harus berisi **persis orang pilot**. Bila ada nama lain, **berhenti** dan jangan kirim.
6. Kolom *Jari* tiap orang harus "jari siap". Bila "tanpa jari" atau konflik, catat dan keluarkan dari pilot.

### C. Kirim

7. Ekspor mesin pilot (arsip). Catat jumlah user di mesin sebelum kirim.
8. Batas per klik 3, centang orang pilot, kirim.
9. Hasil yang diharapkan: dialog **Sukses = jumlah orang pilot**, gagal 0.

### D. Pemeriksaan

| Pemeriksaan | Hasil yang benar |
|---|---|
| Mesin > User di mesin > Cek user (tiap ID) | ADA, nama benar, aktif |
| Jumlah user di mesin | Naik tepat sebanyak orang pilot |
| Mesin > Sidik jari > Baca template (tiap ID) | Jari ada (flag 1; panjang 1272 itu normal) |
| **Tap fisik di mesin** | Berhasil dikenali untuk tiap orang |
| Tarik log mesin | Ada entri tap baru untuk tiap ID |
| Catatan aktivitas (`data\log\sistem`) | Baris kirim lengkap, tanpa PERINGATAN |

## 5. Kapan berhenti

Hentikan pilot dan jangan menambah orang bila salah satu terjadi:

- Dialog kirim menunjukkan Gagal atau dilewati yang tidak dijelaskan.
- Daftar uji kering memuat orang di luar rencana.
- Jumlah user di mesin naik lebih banyak dari orang pilot.
- Tap gagal untuk salah satu orang yang datanya terkirim.
- Mesin tidak merespons setelah proses.

Tempel pesan atau keluaran yang muncul, jangan diulang sebelum dianalisis.

## 6. Pemulihan (celah yang harus diputuskan)

Layar hapus K2 saat ini **hanya menerima ID uji 999xx**. Jadi bila orang pilot salah kirim,
**tidak bisa dihapus lewat aplikasi**. Pilihan:

| Pilihan | Keterangan |
|---|---|
| a. Hapus manual lewat menu admin di mesin | Tidak butuh perubahan kode |
| b. Daftar "ID pilot" terbatas (misalnya maksimal 5 ID, dari berkas terpisah) yang boleh dihapus layar K2 | Perlu perubahan kode dan uji ulang `HapusMesinPilih` dan `HapusMesinTulis`. **Melonggarkan kunci, jadi perlu persetujuan eksplisit** |
| c. Pilot hanya untuk orang yang memang seharusnya ada di mesin pilot menurut aturan | Tidak perlu dihapus. Paling sederhana, tetapi artinya aturan Penempatan harus benar sejak awal |

Usulan: mulai dengan (c) dan (a). Pilihan (b) hanya bila Efendy mau.

## 7. Setelah pilot

- Bila semua pemeriksaan lulus: tambah batch kecil bertahap (misalnya 10), dengan pemeriksaan yang sama.
- Perbarui dokumentasi dan catatan proyek (menunggu perintah "push").
- Belum dirancang: kirim per department, penghapusan user asli, dan mesin tipe SDK terpisah.

## 8. Hasil pelaksanaan (11 Desember 2026)

Orang pilot: satu orang (pemilik proyek), memakai ID sendiri. Dipilih (a) untuk pemulihan: hapus manual di mesin.

| Hal | Hasil |
|---|---|
| Kirim dua kali sebelum tambalan | Dialog melaporkan gagal sebagian (hasil identik), padahal user dan ketiga jari ada di mesin (bacaan skrip, sambungan baru, urutan ReadAllUserID lalu ReadAllTemplate) |
| Penyebab laporan keliru | `Verifikasi` tidak memanggil `ReadAllUserID` sebelum `ReadAllTemplate`. Terbukti pada satu kasus: setelah tambalan, kirim ulang **Sukses** |
| Privilege di mesin pilot | **0**, karena kode mengirim nilai tetap 0 |
| Tap fisik | **Belum diuji** (pengguna tidak di lokasi) |

Pelajaran untuk pilot berikutnya:

- Percayai hanya bacaan dengan sambungan baru dan urutan baca lengkap, bukan dialog hasil semata.
- Putuskan lebih dulu apakah privilege ikut dikirim. Saat ini tidak, sehingga hak admin harus dipulihkan manual.
- Jangan kirim ulang ID yang sudah ada: aplikasi melewatinya.
- Konflik nama di master tidak otomatis mengubah nama di mesin: aplikasi belum bisa memperbarui user yang sudah ada.

Rincian: [../progress/session-log-2026-12-11-pilot.md](../progress/session-log-2026-12-11-pilot.md).
