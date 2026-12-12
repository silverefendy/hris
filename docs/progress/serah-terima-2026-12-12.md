# Serah Terima 12 Des 2026 (rumah ke kantor)

## Sudah selesai dan ada di remote
- Tab Penempatan tampil di MainForm (commit `fae4292`). Dibuka dari tab, 166 ms sampai tampil.
- K3: perbarui nama user di mesin sesuai master (commit `ba2351c`). Tombol "Perbarui nama di mesin..." ada di Penempatan > Rencana kirim.
- 30 dari 31 uji tiruan hijau, termasuk `jalankan_ubah_nama.ps1` (36 uji). Build berhasil tanpa error CS (hanya warning CS0649 di `DatabaseForm.cs`).

## Belum selesai
| Item | Status |
|---|---|
| K3 di mesin sungguhan (tahap 4) | Belum dicoba. Build hijau belum membuktikan K3 benar di mesin |
| Uji `jalankan_shiftdb.ps1` | Merah: T8, T15, T16 |
| Dua jalan ke layar Penempatan | Tab dan tombol "Penempatan..." di Karyawan (dialog). Rencana: tombol jadi pintasan ke tab. Kodenya belum dibaca |
| Status K2 (hapus) | Belum dirangkum dari log sesi 10 dan 11 Des. Jangan hapus karyawan asli sebelum itu |
| `status.md` dan session log | Belum diperbarui untuk tab Penempatan dan K3 |

## Analisis shiftdb
- T8 dan T15 menuntut `user_version == 5`, padahal aplikasi kini di skema 11. Dugaan: uji basi.
- T16 mencari `hdt_sebelum_v5_*.sqlite` di folder `lama`. Belum ada bukti pembuat cadangan dengan nama itu masih ada di `Db.cs`. Cek dulu sebelum mengubah uji, karena bisa jadi bug cadangan yang nyata.

## Langkah di kantor (berurutan)
1. `git pull --rebase`
2. Cek T16: `git grep -n "hdt_sebelum" -- tools/device_tool` dan lihat `Db.cs` sekitar baris 395-420.
3. Pastikan mesin Showroom terjangkau (Cemara tidak menjawab pagi ini).
4. Uji K3 tahap 4: Rencana kirim, pilih Showroom, Perbarui nama di mesin, Tarik ulang user mesin. Centang hanya ID 11992, batas 1. Lakukan di luar jam masuk dan pulang.
5. Karyawan > Ambil user dari mesin, lalu cek jumlah "Nama berbeda" (sebelumnya 33).
6. Setelah lolos: perbarui `status.md` dan session log, lalu putuskan nasib tombol dialog Penempatan.

## Catatan
- Batas nama 24 huruf adalah dugaan dari data.
- Penghapusan (K2) hanya untuk ID uji sampai statusnya jelas.
- Laporan `_laporan_diag*.txt` di root repo jangan di-commit.