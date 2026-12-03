# HRIS: Toggle Komponen dan Insentif Harian per Kategori Hari

Tanggal: 3 Desember 2026. Site: hris-uji.local (produksi belum di-migrate).
Patokan regresi: 101 modul, ERROR 0, GAGAL 0 (3 Des 2026 12:03 WIB).

## Tujuan
Aturan apakah tunjangan atau insentif dibayar saat Cuti, Izin, Sakit, Mangkir, Telat, atau Pulang Cepat bisa berubah, jadi diatur lewat toggle, bukan kode kaku.

## Perubahan
| Bagian | Isi |
|---|---|
| HRIS Pay Component | 6 field `pay_on_cuti/izin/sakit/mangkir/telat/pulang_cepat`; komponen baru otomatis punya toggle |
| HRIS Daily Incentive Rule (Single, baru) | 6 toggle untuk insentif Harian (Employee Pay `incentive_amount`); nilai awal Cuti 0, Izin 0, Sakit 1, Mangkir 0, Telat 1, Pulang Cepat 1 (sama dengan perilaku G1) |
| komponen_slip.py | `kategori_hari`, `_hari_bayar`, `_proporsi`, `status_aman`, `aturan_komponen`, `_kolom_aturan`; `hitung_tunjangan` menerima `hari_status` dan `aturan` |
| tunjangan_slip.py, payroll_summary.py | Meneruskan status hari dan aturan komponen; slip dan Summary memakai aturan yang sama |
| payroll_slip.py | `aturan_insentif_harian()`, `_hari_insentif()`; teks dasar slip mengikuti toggle (contoh "Hadir + Cuti + Sakit lengkap"). Kalau DocType belum ada (produksi), perilaku lama dipakai |

## Kategori hari
Cuti, Izin, Sakit, Mangkir (termasuk belum diklasifikasi, Lainnya, serta Leave Request Ditolak/Menunggu), plus tanda Telat dan Pulang Cepat pada hari Hadir. Hanya status Hadir, Tidak Lengkap, dan Tidak Hadir yang dihitung.

## Baseline komponen lama
Per Hari Hadir: Cuti/Izin/Sakit/Mangkir OFF, Telat/Pulang Cepat ON. Lainnya semua ON. Angka lama tidak berubah (regresi SAMA).

## Uji
uji_toggle_b 21/21, uji_toggle_c (0/0, belum ada komponen aktif), uji_toggle_d 8/8, uji_toggle_e 6/6 (data nyata, rollback). Uji C dan E memakai periode terbaru bila tidak diberi periode.

## Migrate produksi (urutan)
migrate, lalu baseline toggle komponen (SQL), lalu simpan HRIS Daily Incentive Rule sekali, baru restart.

## Tertunda
- Laporan biaya G4a belum mengikuti toggle insentif Harian.
- Aktivasi komponen (TJ_MAKAN, TJ_TRANSPORT, dan lain-lain) dan nilai toggle sesuai kebijakan HRD.
