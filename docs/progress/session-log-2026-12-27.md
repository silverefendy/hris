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
