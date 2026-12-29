# Rencana Backup HRIS / ERPNext

Disusun 29 Desember 2026. Status: **rencana, belum diterapkan**.

Berkas ini ada di repo publik: jangan tulis IP, nama mesin, kata sandi, atau kunci.

## Tujuan
| Target | Nilai usulan |
|---|---|
| Data yang boleh hilang | paling banyak 6 jam (database), 1 hari (berkas) |
| Waktu pemulihan | di hari yang sama |
| Salinan | minimal satu di luar server ERP, terenkripsi |

## Yang sudah berjalan
- `bench backup` otomatis tiap 6 jam (database).
- `scripts/operations/server/backup_harian.sh`: backup penuh database dan berkas tiap hari, disimpan 14 hari di folder site dan di folder backup.

Keterbatasan: berkas yang sama disalin ulang tiap hari, sehingga kebutuhan ruang tumbuh cepat ketika lampiran bertambah.

## Yang harus dibackup
| Isi | Cara |
|---|---|
| Database site produksi | dump tiap hari |
| `private/files` dan `public/files` | incremental |
| `site_config.json` (memuat kunci enkripsi) | ikut, hanya di repositori terenkripsi |
| Konfigurasi nginx, supervisor, bench | ikut tiap hari |
| Kode aplikasi | sudah ada di git; catat commit tiap app |

Site uji tidak perlu disimpan lama.

## Struktur usulan
```
<folder_backup>/
  staging/            dump terbaru sebelum masuk repositori (dibersihkan)
  repo-restic/        repositori restic: terenkripsi, deduplikasi
  log/                log backup dan hasil uji pemulihan
```
Salinan kedua: repositori yang sama disalin ke mesin lain (NAS, server kedua, atau cloud).

## Masa simpan
| Jenis | Disimpan |
|---|---|
| Harian | 7 |
| Mingguan | 4 |
| Bulanan | 12 |
| Folder `private/backups` site | 2 hari |

Contoh perintah retensi: `restic forget --keep-daily 7 --keep-weekly 4 --keep-monthly 12 --prune`.

Masa simpan dokumen karyawan dan data gaji perlu dikonfirmasi ke HRD atau konsultan hukum.

## Pemantauan dan uji pemulihan
- Backup yang gagal harus terlihat (log dan notifikasi).
- Tiap minggu: cek repositori (`restic check`).
- Tiap bulan: pulihkan ke site uji, buka beberapa data dan lampiran, catat hasilnya.
- Kata sandi repositori disimpan di luar server, minimal di dua tempat. Tanpa kata sandi, backup tidak bisa dibuka.

## Tahap penerapan
| Tahap | Isi |
|---|---|
| 1 | Tentukan tujuan salinan kedua |
| 2 | Pasang restic, buat repositori, simpan kata sandi |
| 3 | Skrip backup baru, jalan berdampingan dengan yang lama |
| 4 | Uji pemulihan ke site uji |
| 5 | Matikan cara lama, pendekkan masa simpan folder site |

## Arsip data lama (nanti)
Raw Log lebih dari 2 tahun dapat diekspor ke berkas terkompres lalu dihapus dari database, sesudah masa simpan disetujui HRD.

## Belum diputuskan
- Tujuan salinan kedua.
- Siapa yang menerima notifikasi gagal.
- Persetujuan masa simpan.
