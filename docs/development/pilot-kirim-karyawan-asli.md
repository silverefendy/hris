# Pilot kirim karyawan asli ke satu mesin (Device Tool)

Status: **RANCANGAN, belum disetujui dan belum dijalankan.** Disusun 11 Desember 2026.

Nama dan alamat mesin sengaja tidak dicantumkan di dokumen ini (mengikuti [device-tool-k1-dan-catatan-sdk.md](device-tool-k1-dan-catatan-sdk.md)). Pilihan mesin dan orang ditentukan Efendy saat pilot dijalankan.

## 1. Tujuan

Membuktikan bahwa alur kirim yang sudah lulus untuk ID uji juga bekerja untuk karyawan asli, pada skala sangat kecil, sebelum dipakai lebih luas.

Bukan tujuan pilot ini: mengisi seluruh mesin, mengubah aturan Penempatan secara luas, atau menyentuh mesin yang belum diuji lintas model.

## 2. Dasar (terbukti per 11 Des 2026)

| Bukti | Keterangan |
|---|---|
| Kirim user dan jari ID uji ke satu mesin produksi | Sukses 1. Verifikasi sambungan baru menerima bentuk bacaan 1272 (`CocokJari`) |
| Jari kiriman aplikasi dikenali fisik | Saat user belum ada di mesin, tap gagal. Setelah kiriman aplikasi, tap berhasil |
| Hapus lewat menu K2 | Terhapus dan terverifikasi; catatan aktivitas lengkap; mesin aktif kembali |

Batas bukti: satu user uji, satu jari, satu mesin. Jari user asli (template dari master) belum diuji.

## 3. Keputusan yang diusulkan (perlu disetujui Efendy)

| No | Keputusan | Usulan | Alasan |
|---|---|---|---|
| 1 | Mesin pilot | Satu mesin kecil (sekitar 65 user) yang bersih dari ID uji | Mudah diawasi, dampak kecil |
| 2 | Orang pilot | 1 sampai 3 orang IT yang (a) punya jari tersimpan di master, (b) belum ada di mesin pilot | Bisa langsung tap dan mengecek sendiri. Aplikasi hanya menambah user baru, jadi yang sudah ada di mesin tidak akan muncul |
| 3 | Batas per klik | **3** (bukan 20) | Membatasi dampak bila ada kejutan |
| 4 | Arsip sebelum kirim | "Ekspor mesin ini" untuk mesin pilot | Murah dibuat, bisa jadi pembanding |
| 5 | Waktu | Di luar jam masuk dan pulang | Semua mesin adalah mesin produksi |
| 6 | Cara memasukkan ke Rencana kirim | Aturan Penempatan khusus untuk orang pilot | Alur resmi aplikasi. Bentuk dialog "Tambah aturan" perlu dilihat dulu (langkah 2) |

## 4. Langkah

### A. Persiapan (tidak mengubah mesin)

1. Tab **Karyawan**: pilih calon dengan kolom *Jari tersimpan* lebih dari 0 dan *Ada di mesin* tidak memuat mesin pilot. Catat ID-nya.
2. Tab **Penempatan > Aturan > Tambah aturan...**: buat aturan untuk orang pilot ke mesin pilot. Pakai bentuk pengecualian per orang bila tersedia. Isi dialog ini belum terdokumentasi; catat pilihan yang tidak jelas.
3. **Muat ulang**, lalu tab **Pratinjau per orang**: pastikan hanya orang pilot yang terkena aturan ini.

### B. Uji kering (tetap tidak mengubah mesin)

4. Tab **Rencana kirim**: pilih mesin pilot, "Tarik ulang dan hitung". Kolom *Perlu ditambah* harus sama dengan jumlah orang pilot.
5. Buka **Kirim user ke mesin...**, **Tarik ulang dan hitung** (hanya membaca). Daftar harus berisi **persis orang pilot**. Bila ada nama lain, berhenti dan jangan kirim.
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
| Tap fisik di mesin | Berhasil dikenali untuk tiap orang |
| Tarik log mesin | Ada entri tap baru untuk tiap ID |
| Catatan aktivitas (`data\log\sistem`) | Baris kirim lengkap, tanpa PERINGATAN |

## 5. Kapan berhenti

Hentikan pilot dan jangan menambah orang bila salah satu terjadi:

- Dialog kirim menunjukkan Gagal atau dilewati yang tidak dijelaskan.
- Daftar uji kering memuat orang di luar rencana.
- Jumlah user di mesin naik lebih banyak dari orang pilot.
- Tap gagal untuk salah satu orang yang datanya terkirim.
- Mesin tidak merespons setelah proses.

Catat pesan atau keluaran yang muncul, jangan diulang sebelum dianalisis.

## 6. Pemulihan (celah yang harus diputuskan)

Layar hapus K2 saat ini **hanya menerima ID uji 999xx**. Bila orang pilot salah kirim, **tidak bisa dihapus lewat aplikasi**. Pilihan:

| Pilihan | Keterangan |
|---|---|
| a. Hapus manual lewat menu admin di mesin | Tidak butuh perubahan kode |
| b. Daftar "ID pilot" terbatas (maksimal 5 ID, dari berkas terpisah) yang boleh dihapus layar K2 | Perlu perubahan kode dan uji ulang `HapusMesinPilih` dan `HapusMesinTulis`. Melonggarkan kunci, jadi perlu persetujuan eksplisit |
| c. Pilot hanya untuk orang yang memang seharusnya ada di mesin itu menurut aturan | Tidak perlu dihapus. Paling sederhana, tetapi aturan Penempatan harus benar sejak awal |

Usulan: mulai dengan (c) dan (a). Pilihan (b) hanya bila disetujui.

## 7. Setelah pilot

- Bila semua pemeriksaan lulus: tambah batch kecil bertahap (misalnya 10), dengan pemeriksaan yang sama.
- Perbarui dokumentasi dan status.
- Belum dirancang: kirim per department, penghapusan user asli, dan mesin yang belum diuji lintas model.
