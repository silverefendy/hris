# Permintaan konfirmasi dan data ke HRD (27 Desember 2026)

## A. Aturan cuti
| # | Pertanyaan | Jawaban |
|---|---|---|
| 1 | Perolehan 1 hari tiap tanggal 26, dan 26 Januari adalah perolehan pertama tahun itu? | |
| 2 | Cuti Lebaran lebih banyak dari sisa: kekurangannya memotong cuti tahun berjalan, menjadi minus, atau memotong gaji? | |
| 3 | Cuti Lebaran untuk karyawan di bawah 12 bulan: tetap dibayar atau memotong gaji? | |
| 4 | Setelah 12 bulan: mulai dari 0 lalu bertambah tiap tanggal 26, atau langsung 12? | |
| 5 | Cuti biasa melebihi yang sudah terkumpul: ditolak, boleh minus, atau memotong gaji? | |

## B. Data per karyawan aktif
| Kolom | Isi |
|---|---|
| jenis_gaji | `Bulanan` atau `Harian` |
| nominal | Angka tanpa titik dan "Rp" |
| insentif_harian | Hanya untuk `Harian` |
| jadwal_gaji | Nama `HRIS Payroll Schedule` |
| berlaku_dari | Format `2027-01-01` |
| sisa_cuti_2026 | Sisa per 31 Desember 2026 |

Berkas isian memuat nama dan gaji karyawan. **Jangan disimpan di repo ini** (repo publik).

## C. Yang memasukkan gaji
`HRIS Payroll Admin` hanya dapat memegang gaji `Harian`. Gaji `Bulanan` hanya dapat dimasukkan `HRIS Payroll Manager`, `HRIS Direksi`, atau `System Manager` (K-110).
