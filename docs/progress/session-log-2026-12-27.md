# Session Log 27 Desember 2026

## Hasil uji (dilaporkan Efendy)
- Server: pull dan migrate site uji serta produksi aman; produksi memuat 2 sidebar, field jatah cuti, dan 3 report.
- Sidebar dan jatah cuti lolos (nilai uji 15 sudah dikembalikan ke 12).
- Device Tool bagian D lolos; satu jari sudah dipilih manual, 4 belum.
- Laporan (B4) tidak dilaporkan terpisah.

## Perbaikan
- Payroll Summary: pesan "Pilih Tanggal." muncul saat dibuka, karena muat pertama berjalan sebelum isian terisi.
- Sidebar HRIS Payroll: halaman pertama menjadi Periode Gaji.
- Device Tool 0.9.26: kolom Isi di Pilih jari berbeda; Backup jari menampilkan jumlah yang sudah dipilih manual.

Perbaikan di atas menunggu diterapkan dan diuji.

## Referensi baru
- [data-model-referensi.md](../architecture/data-model-referensi.md)
- [api-referensi.md](../architecture/api-referensi.md)

## Lanjutan (siang)

### Hasil uji (dilaporkan Efendy)
- Laporan (B4) lolos dan Payroll sudah benar.
- Build Device Tool 0.9.26 gagal karena aplikasi masih terbuka; build ulang belum dilaporkan.

### Tinjauan repo
- Kode HRIS tidak memakai DocType, import, atau custom field buatan HRMS; lihat [keputusan-2026-12-27.md](../decisions/keputusan-2026-12-27.md).
- CI gagal; keputusan diperbaiki atau dibuat manual belum diambil.
- Dokumen `status.md`, `roadmap.md`, `CHANGELOG.md`, dan README Device Tool diperbarui.

## Lanjutan (sore)
- Disetujui: lepas `hrms` dari `required_apps` (langkah 1) dan CI menjadi manual; lihat [keputusan-2026-12-27.md](../decisions/keputusan-2026-12-27.md).
- Belum diuji: site uji dan CI manual.
- Dokumen instalasi, konfigurasi, dan troubleshooting diisi.

## Lanjutan (malam)
- Device Tool 0.9.26 sudah di-build dengan versi yang benar; jari berbeda antar mesin sudah beres (dilaporkan Efendy).
- Regresi site uji 18:44: 99 SAMA, 3 BEDA, 0 ERROR, 2 BARU.
- `uji_department_sync` dan `uji_hris_department`: gagal hanya karena sisa department uji `ZZ UJI GR - CML` di site uji (asal belum diketahui).
- `uji_saldo_cuti` C12: cacat uji di akhir tahun. Cuti uji jatuh di 2027, saldo pembanding 2026. Uji diperbaiki; kode aplikasi tidak berubah.
- Uji ulang 21:35-21:37 setelah sisa department uji dihapus: 102 SAMA, 0 BEDA, 0 ERROR, 2 BARU, 0 BARU-GAGAL, 1 UKUR. Patokan disimpan (104 modul).
- Hari libur produksi 25 Des 2026, 1 dan 5 Jan 2027 ada (dicek 21:43).
- HRD: sisa cuti habis akhir Maret. Ditulis rancangan, permintaan ke HRD, dan daftar uji asap. Belum ada perubahan kode.
- 28 Des 05:41: Efendy merinci aturan cuti (perolehan tiap tanggal 26, hangus 27 Maret, masa kerja 12 bulan, cuti bersama Lebaran). Rancangan diperbarui.
