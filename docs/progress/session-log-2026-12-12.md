# Catatan Sesi 12 Desember 2026: Device Tool (tab Penempatan, K3, perbaikan uji)

## Terbukti
| Hal | Bukti |
|---|---|
| Tab Penempatan tampil di MainForm | Tangkapan layar: 166 ms sampai tampil (commit `fae4292`) |
| K3 (perbarui nama di mesin): logika, layar, patch tombol | Build berhasil, `jalankan_ubah_nama.ps1` 36 dari 36 (commit `ba2351c`) |
| Uji `shiftdb` T8, T15, T16 | Basi karena angka skema 5; kini memakai `HdtDatabase.VersiSkema` (commit `63d4ad1`) |
| Seluruh `jalankan_*.ps1` | Hijau, build tanpa error CS |

## Belum terbukti
- K3 di mesin sungguhan (tahap 4): belum dicoba. Batas 24 huruf nama masih dugaan.
- Dialog konflik Master user menampilkan nama HRIS: build lolos, tata letak label belum dilihat di layar.
- Pintasan tombol Penempatan ke tab: build lolos, belum diklik.

## K2 (hapus)
- Layar hapus hanya menerima ID uji 999xx (disengaja). Karyawan asli dihapus manual lewat menu mesin.
- Pembersihan ID uji di mesin yang masih memuatnya belum dilakukan (Tarik ulang dulu, jauhi jam masuk dan pulang).

## Langkah berikutnya
1. Klik tombol Penempatan di Karyawan (harus pindah ke tab) dan buka dialog konflik Master user (cek label).
2. Uji K3 tahap 4: Showroom, ID 11992, batas 1, di luar jam masuk dan pulang.
3. Karyawan, Ambil user dari mesin, lalu cek "Nama berbeda" (sebelumnya 33).
4. Perbarui `status.md` setelah langkah 1 sampai 3.