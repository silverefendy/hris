# Catatan Sesi 28 Desember 2026

## Selesai
| Bagian | Commit |
|---|---|
| Cuti bertahap tahap 1: akrual, sisa lama, hangus, saklar | 10e01ff |
| Impor sisa cuti (template Excel, .xlsx/.csv) | df69739 |
| Tahap 2: cuti bersama Lebaran ke absensi dan potong gaji | d272eb8 |

Regresi di site uji: 105 SAMA, 0 BEDA, 0 ERROR, 2 BARU, 1 UKUR; patokan 107 modul disimpan.

## Tertunda
- Uji browser tahap 2 di site uji.
- Data sisa cuti 2026 dan tanggal cuti bersama 2027 dari HRD.
- Produksi: [../operations/go-live-cuti.md](../operations/go-live-cuti.md).

Aturan: [../business/aturan-cuti.md](../business/aturan-cuti.md).

## Optimasi data
Index Raw Log (employee, waktu, mesin) dan tampilan daftar Working Hour/Raw Log. Pengurangan riwayat dan data mentah ditunda karena ukurannya masih kecil.
