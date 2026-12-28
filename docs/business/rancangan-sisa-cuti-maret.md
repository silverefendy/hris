# Rancangan: perolehan bulanan, cuti Lebaran, dan hangus di Maret

> Sudah diganti oleh [aturan-cuti.md](aturan-cuti.md) (28 Desember 2026).

Status: **usulan, belum disetujui, belum ada kode.** Diperbarui 28 Desember 2026.

## 1. Aturan yang disampaikan Efendy (28 Desember)
1. Cuti bertambah setiap tanggal 26, dihitung mulai Januari (bukan April).
2. Sisa tahun lalu hangus mulai 27 Maret. Tanggal hangus harus bisa diatur.
3. Karyawan baru baru mendapat cuti setelah 12 bulan bekerja.
4. Cuti bersama hanya saat Lebaran, dan otomatis memotong sisa cuti.

Butir 4 mengoreksi catatan 5 Desember bahwa cuti bersama tidak dipakai.

## 2. Contoh (asumsi 1 hari tiap tanggal 26, cuti bersama Lebaran 6 hari)
| Tanggal | Sisa 2025 | Cuti 2026 |
|---|---|---|
| 31 Des 2025 | 8 | 0 |
| 26 Jan | 8 | 1 |
| 26 Feb | 8 | 2 |
| Lebaran (Maret) | 2 | 2 |
| 26 Mar | 2 | 3 |
| 27 Mar | hangus | 3 |
| 26 Apr | - | 4 |

## 3. Pengaturan yang diusulkan (`HRIS Attendance Settings`)
| Pengaturan | Nilai awal |
|---|---|
| Jatah setahun (sudah ada) | 12 |
| Tanggal perolehan tiap bulan | 26 |
| Sisa tahun lalu berlaku sampai | 26 Maret |
| Masa kerja sebelum berhak (bulan) | 12 |

## 4. Perubahan yang diperlukan
- Field baru di `HRIS Attendance Settings` dan `HRIS Leave Balance` (sisa awal dari HRD, sisa lama terpakai dan hangus). Tidak ada field yang diubah atau dihapus. Perlu `bench migrate` dan persetujuan.
- `services/saldo_cuti.py`: jatah dihitung bertahap per tanggal, sisa lama dipakai lebih dulu.
- Cuti Lebaran memakai `HRIS Collective Leave` yang sudah ada, diisi HRD tiap tahun.
- Laporan Saldo Cuti, Leave Request, dan uji disesuaikan.

## 5. Risiko
- Sampai fitur dirilis, HRIS masih memberi 12 hari sejak 1 Januari. Saldonya jangan dipakai sebagai acuan.
- Tanda "jatah habis" pada Working Hour disimpan saat cuti disetujui dan memengaruhi potongan gaji; perlu dihitung ulang bila ada cuti sebelum rilis.
- Perolehan bergantung pada `date_of_joining`; karyawan tanpa tanggal gabung perlu dilengkapi.

## 6. Pertanyaan terbuka
Lihat [../operations/permintaan-ke-hrd-2026-12-27.md](../operations/permintaan-ke-hrd-2026-12-27.md) bagian A.
